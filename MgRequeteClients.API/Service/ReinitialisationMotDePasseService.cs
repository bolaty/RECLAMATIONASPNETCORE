using System.Data;
using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using MgRequeteClients.BLL.Classes;
using MgRequeteClients.BOJ.BusinessObjects;
using MgRequeteClients.Tools.Classes;
using Microsoft.Data.SqlClient;

namespace MgRequeteClients.API.Service
{
    #region Modeles d'echange (DEV-12)

    /// <summary>Corps des appels de la reinitialisation du mot de passe (selon l'endpoint, seuls certains champs servent).</summary>
    public class clsReinitMdp
    {
        public string JETON { get; set; } = "";
        public string CU_MOTDEPASSE { get; set; } = "";
        public string CU_APPELANT { get; set; } = "";     // compte de l'administrateur (ecran Parametres)
        public int? MDP_DUREE { get; set; }
        public string MDP_COMPLEXE { get; set; } = "";
        public string MDP_URLFRONT { get; set; } = "";
        public string LIEN_OPERATEUR { get; set; } = "";  // lien envoye aux operateurs dans les notifications (DEV-04)
        public string LIEN_CLIENT { get; set; } = "";     // lien envoye aux clients dans les notifications (DEV-04)
        public string ATT_SERIE { get; set; } = "";       // DEV-05 : attribution en serie 'O' / 'N' (la fenetre d'attribution reste ouverte apres un succes)
        public MgRequeteClients.DTO.BusinessObjects.clsResultat? clsResultat { get; set; }
    }

    #endregion

    /// <summary>
    /// DEV-12 : remplace l'envoi du mot de passe en clair par un lien a usage unique (e-mail ou SMS).
    /// Le jeton n'est jamais stocke : seule son empreinte SHA-256 l'est (table REQREINITMOTDEPASSE).
    /// </summary>
    public class ReinitialisationMotDePasseService
    {
        private const string MSG_DEMANDE_RECUE =
            "Si les informations saisies correspondent à un compte, un lien de réinitialisation vient d'être envoyé (e-mail ou SMS).";

        private readonly IConfiguration _configuration;
        private readonly ILogger _logger;
        private clsDonnee _clsDonnee;

        public ReinitialisationMotDePasseService(IConfiguration configuration, ILogger logger)
        {
            _configuration = configuration;
            _logger = logger;
            NouvelleConnexion();
        }

        /// <summary>clsDonnee ne sait pas rouvrir une transaction apres l'avoir terminee : une instance neuve par operation.</summary>
        private void NouvelleConnexion()
        {
            _clsDonnee = new clsDonnee(_configuration);
            _clsDonnee.vogCleCryptage = _configuration.GetSection("ApiEndpoints:OE_D").Value ?? string.Empty;
            _clsDonnee.vogUtilisateur = _configuration.GetSection("ApiEndpoints:OE_X").Value ?? string.Empty;
        }

        // ------------------------------------------------------------------ outils

        private static MgRequeteClients.DTO.BusinessObjects.clsResultat Resultat(bool ok, string message, string code = "")
        {
            return new MgRequeteClients.DTO.BusinessObjects.clsResultat
            {
                SL_RESULTAT = ok ? "TRUE" : "FALSE",
                SL_CODEMESSAGE = string.IsNullOrEmpty(code) ? (ok ? "SUCCESS" : "GNE0001") : code,
                SL_MESSAGE = message
            };
        }

        private static string Hacher(string jeton)
        {
            byte[] h = SHA256.HashData(Encoding.UTF8.GetBytes(jeton));
            return Convert.ToHexString(h).ToLowerInvariant();
        }

        private static string NouveauJeton()
        {
            // 32 octets aleatoires cryptographiques, encodes en Base64 "URL-safe" (43 caracteres)
            return Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }

        private DataSet Proc(string requete, string[] noms, object[] valeurs)
        {
            var cmd = new SqlCommand(requete, _clsDonnee.vogObjetConnexionLocal, _clsDonnee.vogObjetTransactionLocal);
            return _clsDonnee.pvgRemplirDataset(cmd, noms, valeurs, true);
        }

        private string LireParametre(string code)
        {
            DataSet ds = Proc("SELECT PP_VALEUR FROM dbo.PARAMETRE WHERE PP_CODEPARAMETRE = @CODE AND SO_CODESOCIETE = '0001'",
                new[] { "@CODE" }, new object[] { code });
            return ds.Tables[0].Rows.Count > 0 ? (ds.Tables[0].Rows[0][0]?.ToString() ?? "").Trim() : "";
        }

        private bool Simulation => string.Equals(_configuration["Notifications:Simulation"], "true", StringComparison.OrdinalIgnoreCase);

        /// <summary>Regle de complexite (si activee) : 8 caracteres minimum, au moins une lettre et un chiffre.</summary>
        private static string? ControlerMotDePasse(string mdp, bool complexite)
        {
            if (string.IsNullOrWhiteSpace(mdp)) return "Le mot de passe est obligatoire.";
            if (mdp.Length > 100) return "Le mot de passe est trop long (100 caractères maximum).";
            // la procedure de connexion historique concatene le mot de passe dans une requete : l'apostrophe casserait la connexion
            if (mdp.Contains('\'')) return "Le caractère ' (apostrophe) n'est pas autorisé dans le mot de passe.";
            if (complexite)
            {
                if (mdp.Length < 8) return "Le mot de passe doit contenir au moins 8 caractères.";
                if (!mdp.Any(char.IsLetter) || !mdp.Any(char.IsDigit)) return "Le mot de passe doit contenir au moins une lettre et un chiffre.";
            }
            return null;
        }

        // ------------------------------------------------------------------ 1. demande du lien

        /// <summary>
        /// Saisie : e-mail OU telephone + login. Cree un jeton et envoie le lien par e-mail (si la saisie contient @) ou SMS.
        /// La reponse est identique que le compte existe ou non (pas de revelation des comptes).
        /// </summary>
        public MgRequeteClients.DTO.BusinessObjects.clsResultat Demander(string contact, string login)
        {
            contact = (contact ?? "").Trim();
            login = (login ?? "").Trim();
            if (contact.Length == 0 || login.Length == 0 || contact.Length > 1000 || login.Length > 1000)
                return Resultat(false, "Veuillez renseigner l'e-mail ou le téléphone, ainsi que le login.");

            bool parEmail = contact.Contains('@');
            string jeton = NouveauJeton();
            string urlFront;
            string lien;
            string nom = "", agence = "", emailExp = "", mdpExp = "";
            int duree = 30;

            try
            {
                NouvelleConnexion();
                _clsDonnee.pvgDemarrerTransaction();

                urlFront = LireParametre("MDPUF").TrimEnd('/');
                if (urlFront.Length == 0)
                {
                    _clsDonnee.pvgTerminerTransaction(true);
                    _logger.LogError("DEV-12 : parametre MDPUF (adresse du front) non renseigne, aucun lien ne peut etre genere.");
                    return Resultat(false, "La réinitialisation du mot de passe n'est pas encore configurée. Veuillez contacter votre administrateur.");
                }
                lien = urlFront + "/auth/resetPassword?token=" + jeton;

                DataSet ds = Proc("EXEC dbo.PS_REQREINITMDP_DEMANDE @CONTACT, @LOGIN, @JETONHASH, @CODECRYPTAGE",
                    new[] { "@CONTACT", "@LOGIN", "@JETONHASH", "@CODECRYPTAGE" },
                    new object[] { contact, login, Hacher(jeton), _clsDonnee.vogCleCryptage });

                DataRow r = ds.Tables[0].Rows[0];
                if (r["SL_RESULTAT"].ToString() != "TRUE" || !Convert.ToBoolean(r["RM_ENVOYER"]))
                {
                    // compte inconnu ou trop de demandes : meme reponse, rien n'est envoye
                    _clsDonnee.pvgTerminerTransaction(false);
                    if (r["SL_RESULTAT"].ToString() == "TRUE")
                        _logger.LogWarning("DEV-12 : demande de reinitialisation limitee (trop de demandes) pour le compte {Compte}.", r["CU_CODECOMPTEUTULISATEUR"]);
                    return Resultat(true, MSG_DEMANDE_RECUE);
                }

                agence = r["AG_CODEAGENCE"].ToString() ?? "";
                nom = r["CU_NOMUTILISATEUR"].ToString() ?? "";
                duree = Convert.ToInt32(r["RM_DUREEMINUTES"]);

                if (parEmail && !Simulation)
                {
                    // expediteur = parametres e-mail de l'agence du compte (comme le flux historique)
                    var bll = new clsReqniveausatisfactionWSBLL();
                    var envoi = new clsObjetEnvoi();
                    envoi.OE_PARAM = new string[] { agence };
                    DataSet dsAg = bll.pvgChargerDansDataSetAgence(_clsDonnee, envoi);
                    foreach (DataRow ag in dsAg.Tables[0].Rows)
                    {
                        emailExp = ag["AG_EMAIL"].ToString() ?? "";
                        mdpExp = ag["AG_EMAILMOTDEPASSE"].ToString() ?? "";
                    }
                }

                if (!parEmail)
                {
                    string sms = "Pour réinitialiser votre mot de passe, ouvrez ce lien (valable " + duree + " min) : " + lien;
                    if (Simulation)
                    {
                        _logger.LogWarning("DEV-12 SIMULATION SMS vers {Tel} : {Lien}", contact, lien);
                    }
                    else
                    {
                        var smsBll = new clsSmsoutWSBLL();
                        clsParams retour = smsBll.pvgTraitementSmsSimple(_clsDonnee, agence, contact, sms, new DateTime(1900, 1, 1), "", "", "");
                        if (retour == null || retour.SL_RESULTAT != "TRUE")
                        {
                            _clsDonnee.pvgTerminerTransaction(true);
                            _logger.LogError("DEV-12 : echec d'envoi du SMS de reinitialisation : {Msg}", retour?.SL_MESSAGE);
                            return Resultat(false, "Le SMS n'a pas pu être envoyé. Veuillez réessayer plus tard.");
                        }
                    }
                }

                _clsDonnee.pvgTerminerTransaction(false);   // valide le jeton (et le SMS) avant l'envoi de l'e-mail
            }
            catch (Exception ex)
            {
                try { _clsDonnee.pvgTerminerTransaction(true); } catch { }
                _logger.LogError(ex, "DEV-12 : erreur pendant la demande de reinitialisation");
                return Resultat(false, "Une erreur est survenue. Veuillez réessayer plus tard.");
            }

            if (parEmail)
            {
                if (Simulation)
                {
                    _logger.LogWarning("DEV-12 SIMULATION E-MAIL vers {Email} : {Lien}", contact, lien);
                    return Resultat(true, MSG_DEMANDE_RECUE);
                }
                try
                {
                    EnvoyerEmail(emailExp, mdpExp, contact, nom, lien, duree);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "DEV-12 : echec d'envoi de l'e-mail de reinitialisation");
                    return Resultat(false, "L'e-mail n'a pas pu être envoyé. Veuillez réessayer plus tard.");
                }
            }
            return Resultat(true, MSG_DEMANDE_RECUE);
        }

        private void EnvoyerEmail(string expediteur, string motDePasseExpediteur, string destinataire, string nom, string lien, int duree)
        {
            if (string.IsNullOrWhiteSpace(expediteur) || string.IsNullOrWhiteSpace(motDePasseExpediteur))
                throw new InvalidOperationException("L'expediteur e-mail de l'agence (AG_EMAIL / AG_EMAILMOTDEPASSE) n'est pas renseigne.");

            string hote = _configuration["Smtp:Host"] ?? "smtp.gmail.com";
            int port = int.TryParse(_configuration["Smtp:Port"], out int p) ? p : 587;
            string corps =
                "Bonjour" + (string.IsNullOrWhiteSpace(nom) ? "" : " " + nom) + ",\r\n\r\n" +
                "Vous avez demandé la réinitialisation de votre mot de passe.\r\n" +
                "Cliquez sur le lien ci-dessous pour choisir un nouveau mot de passe (valable " + duree + " minutes, utilisable une seule fois) :\r\n\r\n" +
                lien + "\r\n\r\n" +
                "Si vous n'êtes pas à l'origine de cette demande, ignorez ce message : votre mot de passe actuel reste inchangé.";

            using var message = new MailMessage(expediteur, destinataire, "Réinitialisation de votre mot de passe", corps)
            {
                BodyEncoding = Encoding.UTF8,
                SubjectEncoding = Encoding.UTF8
            };
            using var smtp = new SmtpClient(hote, port)
            {
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential(expediteur, motDePasseExpediteur),
                EnableSsl = true,
                Timeout = 15000 // DEV-10 : meme delai maximal que les autres e-mails
            };
            smtp.Send(message);
        }

        // ------------------------------------------------------------------ 2. verification du lien

        public MgRequeteClients.DTO.BusinessObjects.clsResultat VerifierLien(string jeton, out string complexe)
        {
            complexe = "N";
            if (string.IsNullOrWhiteSpace(jeton) || jeton.Length > 200)
                return Resultat(false, "Ce lien est invalide ou a expiré. Veuillez refaire une demande.", "GNE0285");
            try
            {
                NouvelleConnexion();
                _clsDonnee.pvgDemarrerTransaction();
                DataSet ds = Proc("EXEC dbo.PS_REQREINITMDP_VALIDER @JETONHASH, @MOTDEPASSE, @APPLIQUER, @CODECRYPTAGE",
                    new[] { "@JETONHASH", "@MOTDEPASSE", "@APPLIQUER", "@CODECRYPTAGE" },
                    new object[] { Hacher(jeton.Trim()), "", false, _clsDonnee.vogCleCryptage });
                _clsDonnee.pvgTerminerTransaction(false);
                DataRow r = ds.Tables[0].Rows[0];
                complexe = r["MDP_COMPLEXE"].ToString() ?? "N";
                return Resultat(r["SL_RESULTAT"].ToString() == "TRUE", r["SL_MESSAGE"].ToString() ?? "", r["SL_CODEMESSAGE"].ToString() ?? "");
            }
            catch (Exception ex)
            {
                try { _clsDonnee.pvgTerminerTransaction(true); } catch { }
                _logger.LogError(ex, "DEV-12 : erreur pendant la verification du lien");
                return Resultat(false, "Une erreur est survenue. Veuillez réessayer plus tard.");
            }
        }

        // ------------------------------------------------------------------ 3. nouveau mot de passe

        public MgRequeteClients.DTO.BusinessObjects.clsResultat Reinitialiser(string jeton, string nouveauMotDePasse)
        {
            string complexe;
            var verif = VerifierLien(jeton, out complexe);
            if (verif.SL_RESULTAT != "TRUE") return verif;

            string? erreur = ControlerMotDePasse(nouveauMotDePasse, complexe == "O");
            if (erreur != null) return Resultat(false, erreur, "GNE0288");

            try
            {
                NouvelleConnexion();
                _clsDonnee.pvgDemarrerTransaction();
                // meme convention que le changement de mot de passe historique : mot de passe stocke en majuscules
                DataSet ds = Proc("EXEC dbo.PS_REQREINITMDP_VALIDER @JETONHASH, @MOTDEPASSE, @APPLIQUER, @CODECRYPTAGE",
                    new[] { "@JETONHASH", "@MOTDEPASSE", "@APPLIQUER", "@CODECRYPTAGE" },
                    new object[] { Hacher(jeton.Trim()), nouveauMotDePasse.ToUpperInvariant(), true, _clsDonnee.vogCleCryptage });
                DataRow r = ds.Tables[0].Rows[0];
                bool ok = r["SL_RESULTAT"].ToString() == "TRUE";
                _clsDonnee.pvgTerminerTransaction(!ok);
                if (ok) _logger.LogInformation("DEV-12 : mot de passe reinitialise via lien.");
                return Resultat(ok, r["SL_MESSAGE"].ToString() ?? "", r["SL_CODEMESSAGE"].ToString() ?? "");
            }
            catch (Exception ex)
            {
                try { _clsDonnee.pvgTerminerTransaction(true); } catch { }
                _logger.LogError(ex, "DEV-12 : erreur pendant la reinitialisation du mot de passe");
                return Resultat(false, "Une erreur est survenue. Veuillez réessayer plus tard.");
            }
        }

        /// <summary>Adresse web absolue http(s), sans espace ni parametres de requete (liens des notifications).</summary>
        private static bool LienValide(string lien)
        {
            return lien.Length > 0 && lien.Length <= 500
                && Uri.TryCreate(lien, UriKind.Absolute, out Uri? u)
                && (u.Scheme == Uri.UriSchemeHttp || u.Scheme == Uri.UriSchemeHttps)
                && !lien.Any(c => char.IsWhiteSpace(c) || char.IsControl(c))
                && string.IsNullOrEmpty(u.Query) && string.IsNullOrEmpty(u.Fragment);
        }

        // ------------------------------------------------------------------ 4. ecran Parametres (admins)

        /// <summary>Lit (enregistrer=false) ou enregistre (enregistrer=true) les 3 parametres. Reserve aux ADMIN LOCAL / ADMIN RESEAU.</summary>
        public clsReinitMdp Parametres(string appelant, bool enregistrer, int? duree, string complexe, string urlFront, string lienOperateur = "", string lienClient = "", string attributionSerie = "")
        {
            var rep = new clsReinitMdp();
            if (!decimal.TryParse(appelant, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out decimal cu))
            {
                rep.clsResultat = Resultat(false, "Accès refusé : réservé aux administrateurs.", "GNE0286");
                return rep;
            }

            string url = (urlFront ?? "").Trim();
            if (enregistrer && url.Length > 0)
            {
                if (url.Length > 500 || !Uri.TryCreate(url, UriKind.Absolute, out Uri? u) || (u.Scheme != Uri.UriSchemeHttp && u.Scheme != Uri.UriSchemeHttps)
                    || url.Any(c => char.IsWhiteSpace(c) || char.IsControl(c)) || !string.IsNullOrEmpty(u.Query) || !string.IsNullOrEmpty(u.Fragment))
                {
                    rep.clsResultat = Resultat(false, "L'adresse du front doit être une adresse web complète, par exemple https://reclamation.exemple.com", "GNE0287");
                    return rep;
                }
                url = url.TrimEnd('/');
            }

            // DEV-04 : liens envoyes dans les notifications (obligatoires a l'enregistrement, termines par "/" comme dans les gabarits)
            string lienOp = (lienOperateur ?? "").Trim();
            string lienCl = (lienClient ?? "").Trim();
            if (enregistrer)
            {
                if (!LienValide(lienOp) || !LienValide(lienCl))
                {
                    rep.clsResultat = Resultat(false, "Le lien des opérateurs et le lien des clients doivent être des adresses web complètes, par exemple https://reclamation.exemple.com:1020/", "GNE0287");
                    return rep;
                }
                if (!lienOp.EndsWith("/")) lienOp += "/";
                if (!lienCl.EndsWith("/")) lienCl += "/";
            }

            // DEV-05 : option "attribution en serie" (O ou N ; vide = inchangee)
            string serie = (attributionSerie ?? "").Trim().ToUpperInvariant();
            if (enregistrer && serie.Length > 0 && serie != "O" && serie != "N")
            {
                rep.clsResultat = Resultat(false, "Valeur invalide pour l'attribution en série.", "GNE0287");
                return rep;
            }

            try
            {
                NouvelleConnexion();
                _clsDonnee.pvgDemarrerTransaction();
                DataSet ds = Proc("EXEC dbo.PS_REQREINITMDP_PARAM @TYPEOPERATION, @CU_APPELANT, @DUREE, @COMPLEXITE, @URLFRONT, @URLOPERATEUR, @URLCLIENT, @ATTSERIE",
                    new[] { "@TYPEOPERATION", "@CU_APPELANT", "@DUREE", "@COMPLEXITE", "@URLFRONT", "@URLOPERATEUR", "@URLCLIENT", "@ATTSERIE" },
                    new object[] { enregistrer ? 1 : 0, cu, duree.HasValue ? duree.Value : DBNull.Value, string.IsNullOrEmpty(complexe) ? "N" : complexe, url, lienOp, lienCl, (enregistrer && serie.Length > 0) ? serie : DBNull.Value });
                DataRow r = ds.Tables[0].Rows[0];
                bool ok = r["SL_RESULTAT"].ToString() == "TRUE";
                _clsDonnee.pvgTerminerTransaction(!ok);
                rep.MDP_DUREE = Convert.ToInt32(r["MDP_DUREE"]);
                rep.MDP_COMPLEXE = r["MDP_COMPLEXE"].ToString() ?? "N";
                rep.MDP_URLFRONT = r["MDP_URLFRONT"].ToString() ?? "";
                rep.LIEN_OPERATEUR = r["LIEN_OPERATEUR"].ToString() ?? "";
                rep.LIEN_CLIENT = r["LIEN_CLIENT"].ToString() ?? "";
                rep.ATT_SERIE = r["ATT_SERIE"].ToString() ?? "N";
                rep.clsResultat = Resultat(ok, r["SL_MESSAGE"].ToString() ?? "", r["SL_CODEMESSAGE"].ToString() ?? "");
                if (ok && enregistrer) _logger.LogInformation("Parametres (reinitialisation du mot de passe, liens des notifications) modifies par le compte {Compte}.", cu);
                return rep;
            }
            catch (Exception ex)
            {
                try { _clsDonnee.pvgTerminerTransaction(true); } catch { }
                _logger.LogError(ex, "DEV-12 : erreur pendant la lecture/ecriture des parametres");
                rep.clsResultat = Resultat(false, "Une erreur est survenue. Veuillez réessayer plus tard.");
                return rep;
            }
        }
    }
}
