using System.Globalization;
using System.Reflection;
using log4net;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace MgRequeteClients.API.Service
{
    /// <summary>
    /// Limite 1 de DEV-11 : outils partages par le filtre d'authentification et les controleurs.
    /// </summary>
    public static class AuthApi
    {
        private static readonly ILog Log = LogManager.GetLogger(MethodBase.GetCurrentMethod()!.DeclaringType);

        private const string CLE_COMPTE = "AUTH_COMPTE";

        /// <summary>Compte appelant etabli par le serveur a partir du jeton (null : pas de jeton valide).</summary>
        public static decimal? Compte(HttpContext c) => c.Items.TryGetValue(CLE_COMPTE, out object? v) && v is decimal d ? d : null;

        public static void DefinirCompte(HttpContext c, decimal compte) => c.Items[CLE_COMPTE] = compte;

        /// <summary>Jeton presente dans « Authorization: Bearer ... », ou null.</summary>
        public static string? Jeton(HttpContext c)
        {
            string h = c.Request.Headers.Authorization.ToString();
            if (string.IsNullOrWhiteSpace(h)) return null;
            const string prefixe = "Bearer ";
            if (!h.StartsWith(prefixe, StringComparison.OrdinalIgnoreCase)) return null;
            string j = h.Substring(prefixe.Length).Trim();
            return j.Length == 0 ? null : j;
        }

        /// <summary>
        /// Compte appelant a retenir pour une regle metier : celui du jeton quand il existe (le navigateur ne peut plus se faire passer pour un autre),
        /// sinon la valeur declaree par le client (modes Off et Observer uniquement : en mode Appliquer il y a toujours un jeton).
        /// </summary>
        public static string Appelant(HttpContext c, string? declare)
        {
            decimal? cu = Compte(c);
            if (!cu.HasValue) return declare ?? "";
            string reel = cu.Value.ToString(CultureInfo.InvariantCulture);
            if (!string.IsNullOrEmpty(declare) && declare != reel)
                Log.Warn($"AUTH : le compte declare par le navigateur ({declare}) differe de celui de la session ({reel}) sur {c.Request.Path} : la session fait foi.");
            return reel;
        }

        /// <summary>
        /// Controle un droit cote serveur. Renvoie null si l'action est permise, sinon le message a renvoyer.
        /// Mode Off : jamais de refus. Mode Observer : le manquement est journalise mais l'action reste permise.
        /// </summary>
        public static string? Verifier(HttpContext c, SessionApiService sessions, string action, Func<decimal, bool> regle, string message)
        {
            ModeAuth mode = sessions.Mode;
            if (mode == ModeAuth.Off) return null;
            decimal? cu = Compte(c);
            bool ok = cu.HasValue && regle(cu.Value);
            if (ok) return null;
            string qui = cu.HasValue ? cu.Value.ToString(CultureInfo.InvariantCulture) : "inconnu";
            if (mode == ModeAuth.Observer)
            {
                Log.Warn($"AUTH-OBSERVER : {action} serait refuse (compte {qui}) : {message}");
                return null;
            }
            Log.Warn($"AUTH : {action} refuse (compte {qui}) : {message}");
            return message;
        }

        /// <summary>Reponse « TABLE[0].SL_RESULTAT/SL_MESSAGE » (meme forme que pvgAjouterdroitOperateur) pour un refus.</summary>
        public static string RefusTable(string message)
        {
            var o = new JObject { ["TABLE"] = new JArray(new JObject { ["SL_RESULTAT"] = "FALSE", ["SL_MESSAGE"] = message, ["SL_CODEMESSAGE"] = "GNE0286" }) };
            return JsonConvert.SerializeObject(o.ToString());
        }

        /// <summary>Reponse « {nomResult:{clsResultat:{...}}} » pour un refus : un OBJET (comme pvgMajUtilisateurs en succes), pas une liste,
        /// car l'ecran lit directement « .clsResultat » (une liste faisait planter l'ecran et laissait le spinner tourner).</summary>
        public static string RefusResultat(string nomResultat, string message)
        {
            var o = new JObject
            {
                [nomResultat] = new JObject
                {
                    ["clsResultat"] = new JObject { ["SL_RESULTAT"] = "FALSE", ["SL_MESSAGE"] = message, ["SL_CODEMESSAGE"] = "GNE0286" }
                }
            };
            return o.ToString(Formatting.Indented);
        }
    }

    /// <summary>
    /// Limite 1 de DEV-11 : exige un jeton de session valide sur toutes les routes de l'API, sauf celles utilisees avant la connexion.
    /// Mode (Auth:Mode) : Off = aucun controle ; Observer = journalise sans refuser ; Appliquer (defaut) = reponse 401.
    /// </summary>
    public class AuthApiMiddleware
    {
        private static readonly ILog Log = LogManager.GetLogger(MethodBase.GetCurrentMethod()!.DeclaringType);

        /// <summary>Routes utilisables sans session : connexion, mot de passe oublie / reinitialisation, nom de la structure (page de connexion),
        /// formulaire public « nouvelle reclamation » de la page de connexion, premiere connexion (identifiants dans la requete) et deconnexion.</summary>
        private static readonly HashSet<string> Publiques = new(StringComparer.OrdinalIgnoreCase)
        {
            "pvgLogin", "pvgPasswordRequest", "pvgForgotPassword", "pvgVerifierLienMotDePasse", "pvgReinitialiserMotDePasse",
            "pvgNomDeLaStructure", "pvgEnvoiEmail", "pvgUpdateFirstconnexion", "pvgDeconnexion",
            "pvgVersion" //04/12/2026 jijo : numero de version de l'API, affiche sur la page de connexion
        };

        private readonly RequestDelegate _next;

        public AuthApiMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        private static bool EstRouteApi(string chemin) =>
            chemin.StartsWith("/RequeteClientsClasse.svc/", StringComparison.OrdinalIgnoreCase) ||
            chemin.StartsWith("/Agence.svc/", StringComparison.OrdinalIgnoreCase);

        public async Task InvokeAsync(HttpContext ctx, SessionApiService sessions)
        {
            string chemin = ctx.Request.Path.Value ?? "";
            if (!EstRouteApi(chemin) || HttpMethods.IsOptions(ctx.Request.Method))
            {
                await _next(ctx);
                return;
            }

            ModeAuth mode = sessions.Mode;
            if (mode == ModeAuth.Off)
            {
                await _next(ctx);
                return;
            }

            string action = chemin.Substring(chemin.LastIndexOf('/') + 1);
            string? jeton = AuthApi.Jeton(ctx);
            decimal? compte = jeton == null ? null : sessions.Valider(jeton);
            if (compte.HasValue) AuthApi.DefinirCompte(ctx, compte.Value);

            if (compte.HasValue || Publiques.Contains(action))
            {
                await _next(ctx);
                return;
            }

            string motif = jeton == null ? "aucun jeton" : "jeton invalide ou expire";
            if (mode == ModeAuth.Observer)
            {
                Log.Warn($"AUTH-OBSERVER : {ctx.Request.Method} {chemin} serait refuse ({motif}).");
                await _next(ctx);
                return;
            }

            Log.Warn($"AUTH : {ctx.Request.Method} {chemin} refuse ({motif}).");
            ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
            ctx.Response.ContentType = "application/json; charset=utf-8";
            await ctx.Response.WriteAsync("{\"Erreur\":\"Session absente ou expirée : reconnectez-vous.\",\"Code\":\"AUTH401\"}");
        }
    }
}
