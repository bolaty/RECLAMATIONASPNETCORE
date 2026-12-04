using System.Collections.Concurrent;
using System.Data;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using log4net;
using MgRequeteClients.Tools.Classes;
using Microsoft.Data.SqlClient;

namespace MgRequeteClients.API.Service
{
    /// <summary>
    /// Mode de fonctionnement de la protection de l'API (reglage Auth:Mode, variable d'environnement Auth__Mode).
    /// </summary>
    public enum ModeAuth
    {
        /// <summary>Aucun controle (comportement d'avant) : a n'utiliser que pour revenir en arriere.</summary>
        Off,
        /// <summary>Les requetes sans jeton valide sont acceptees mais journalisees (« AUTH-OBSERVER ») : phase de recette.</summary>
        Observer,
        /// <summary>Les requetes sans jeton valide sont refusees (401). Valeur par defaut.</summary>
        Appliquer
    }

    /// <summary>
    /// Limite 1 de DEV-11 : sessions de l'API. Le jeton est genere a la connexion (pvgLogin), renvoye au front une seule fois et
    /// stocke SEULEMENT sous forme d'empreinte SHA-256 dans la table REQSESSIONAPI (comme les jetons de reinitialisation du mot de passe).
    /// Chaque requete protegee doit presenter « Authorization: Bearer &lt;jeton&gt; » : le compte appelant est alors connu du serveur
    /// et ne depend plus de ce que le navigateur declare (CU_APPELANT).
    /// Reglages (appsettings « Auth » ou variables d'environnement « Auth__... ») :
    ///   Mode (Off / Observer / Appliquer, defaut Appliquer), InactiviteMinutes (defaut 120), DureeMaxHeures (defaut 12),
    ///   OriginesAutorisees (liste des adresses du front pour CORS ; vide = toutes, comme avant).
    /// </summary>
    public class SessionApiService
    {
        private static readonly ILog Log = LogManager.GetLogger(MethodBase.GetCurrentMethod()!.DeclaringType);

        private sealed class Entree
        {
            public decimal Compte;
            public DateTime Expiration;       // limite absolue
            public DateTime DerniereActivite; // derniere ecriture en base (limite l'ecriture a une par minute)
        }

        private readonly IConfiguration _configuration;
        private readonly ConcurrentDictionary<string, Entree> _cache = new();
        private bool _tableVerifiee;
        private readonly object _verrou = new();

        public SessionApiService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // ------------------------------------------------------------------ reglages

        public ModeAuth Mode
        {
            get
            {
                string v = (_configuration["Auth:Mode"] ?? "").Trim();
                return Enum.TryParse(v, true, out ModeAuth m) ? m : ModeAuth.Appliquer;
            }
        }

        private int InactiviteMinutes => Math.Max(1, int.TryParse(_configuration["Auth:InactiviteMinutes"], out int v) ? v : 120);
        private int DureeMaxHeures => Math.Max(1, int.TryParse(_configuration["Auth:DureeMaxHeures"], out int v) ? v : 12);

        // ------------------------------------------------------------------ base

        private clsDonnee NouvelleConnexion()
        {
            var d = new clsDonnee(_configuration);
            d.vogCleCryptage = _configuration.GetSection("ApiEndpoints:OE_D").Value ?? string.Empty;
            d.vogUtilisateur = _configuration.GetSection("ApiEndpoints:OE_X").Value ?? string.Empty;
            return d;
        }

        private static DataSet Req(clsDonnee d, string sql, params (string Nom, object? Valeur)[] p)
        {
            var cmd = new SqlCommand(sql, d.vogObjetConnexionLocal, d.vogObjetTransactionLocal);
            return d.pvgRemplirDataset(cmd, p.Select(x => x.Nom).ToArray(), p.Select(x => x.Valeur ?? DBNull.Value).ToArray(), true);
        }

        /// <summary>Cree la table si le script SQL n'a pas encore ete joue (meme definition que SQL/DEV-11_sessions_api.sql).</summary>
        private void AssurerTable(clsDonnee d)
        {
            if (_tableVerifiee) return;
            lock (_verrou)
            {
                if (_tableVerifiee) return;
                Req(d,
                    "IF OBJECT_ID(N'dbo.REQSESSIONAPI', N'U') IS NULL " +
                    "BEGIN " +
                    "CREATE TABLE dbo.REQSESSIONAPI (" +
                    "SE_JETONHASH varchar(64) NOT NULL, " +
                    "CU_CODECOMPTEUTULISATEUR decimal(35,0) NOT NULL, " +
                    "SE_DATECREATION datetime NOT NULL CONSTRAINT DF_REQSESSIONAPI_CREATION DEFAULT (GETDATE()), " +
                    "SE_DATEEXPIRATION datetime NOT NULL, " +
                    "SE_DERNIEREACTIVITE datetime NOT NULL CONSTRAINT DF_REQSESSIONAPI_ACTIVITE DEFAULT (GETDATE()), " +
                    "SE_ADRESSEIP varchar(64) NULL, " +
                    "CONSTRAINT PK_REQSESSIONAPI PRIMARY KEY (SE_JETONHASH)); " +
                    "CREATE INDEX IX_REQSESSIONAPI_COMPTE ON dbo.REQSESSIONAPI (CU_CODECOMPTEUTULISATEUR); " +
                    "END; SELECT 1");
                _tableVerifiee = true;
            }
        }

        private static string Empreinte(string jeton)
        {
            byte[] h = SHA256.HashData(Encoding.UTF8.GetBytes(jeton));
            return Convert.ToHexString(h).ToLowerInvariant();
        }

        // ------------------------------------------------------------------ cycle de vie

        /// <summary>Ouvre une session pour le compte (apres un login reussi) et renvoie le jeton en clair (a ne jamais journaliser).</summary>
        public string? Creer(string compte, string? adresseIp)
        {
            if (!decimal.TryParse(compte, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out decimal cu)) return null;
            clsDonnee d = NouvelleConnexion();
            try
            {
                d.pvgDemarrerTransaction();
                AssurerTable(d);
                string jeton = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
                string hash = Empreinte(jeton);
                DateTime expiration = DateTime.Now.AddHours(DureeMaxHeures);
                // purge des sessions expirees (limite absolue ou inactivite), a chaque ouverture
                Req(d, "DELETE FROM dbo.REQSESSIONAPI WHERE SE_DATEEXPIRATION < GETDATE() OR SE_DERNIEREACTIVITE < DATEADD(MINUTE, -@I, GETDATE()); SELECT 1",
                    ("@I", InactiviteMinutes));
                Req(d, "INSERT INTO dbo.REQSESSIONAPI (SE_JETONHASH, CU_CODECOMPTEUTULISATEUR, SE_DATEEXPIRATION, SE_ADRESSEIP) VALUES (@H, @C, @E, @IP); SELECT 1",
                    ("@H", hash), ("@C", cu), ("@E", expiration), ("@IP", string.IsNullOrEmpty(adresseIp) ? null : (adresseIp.Length > 64 ? adresseIp.Substring(0, 64) : adresseIp)));
                d.pvgTerminerTransaction(false);
                _cache[hash] = new Entree { Compte = cu, Expiration = expiration, DerniereActivite = DateTime.Now };
                return jeton;
            }
            catch (Exception ex)
            {
                try { d.pvgTerminerTransaction(true); } catch { }
                Log.Error("Creation de session impossible : " + ex.Message);
                return null;
            }
        }

        /// <summary>Renvoie le compte (code) du jeton s'il est valide, sinon null. Prolonge la session (inactivite) au plus une fois par minute.</summary>
        public decimal? Valider(string jeton)
        {
            if (string.IsNullOrWhiteSpace(jeton) || jeton.Length > 200) return null;
            string hash = Empreinte(jeton);
            DateTime maintenant = DateTime.Now;
            TimeSpan inactivite = TimeSpan.FromMinutes(InactiviteMinutes);

            if (_cache.TryGetValue(hash, out Entree? e) && e != null)
            {
                if (e.Expiration < maintenant || maintenant - e.DerniereActivite > inactivite)
                {
                    _cache.TryRemove(hash, out _);
                    Supprimer(hash, true);
                    return null;
                }
                if (maintenant - e.DerniereActivite > TimeSpan.FromMinutes(1)) { e.DerniereActivite = maintenant; Toucher(hash); }
                return e.Compte;
            }

            // absent du cache (ex. API redemarree) : relecture en base
            clsDonnee d = NouvelleConnexion();
            try
            {
                d.pvgDemarrerTransaction();
                AssurerTable(d);
                DataSet ds = Req(d,
                    "SELECT CU_CODECOMPTEUTULISATEUR, SE_DATEEXPIRATION, SE_DERNIEREACTIVITE FROM dbo.REQSESSIONAPI WHERE SE_JETONHASH = @H",
                    ("@H", hash));
                d.pvgTerminerTransaction(true);
                if (ds.Tables[0].Rows.Count == 0) return null;
                DataRow r = ds.Tables[0].Rows[0];
                var n = new Entree
                {
                    Compte = Convert.ToDecimal(r["CU_CODECOMPTEUTULISATEUR"]),
                    Expiration = Convert.ToDateTime(r["SE_DATEEXPIRATION"]),
                    DerniereActivite = Convert.ToDateTime(r["SE_DERNIEREACTIVITE"])
                };
                if (n.Expiration < maintenant || maintenant - n.DerniereActivite > inactivite)
                {
                    Supprimer(hash, true);
                    return null;
                }
                n.DerniereActivite = maintenant;
                _cache[hash] = n;
                Toucher(hash);
                return n.Compte;
            }
            catch (Exception ex)
            {
                try { d.pvgTerminerTransaction(true); } catch { }
                Log.Error("Validation de session impossible : " + ex.Message);
                return null;
            }
        }

        private void Toucher(string hash)
        {
            clsDonnee d = NouvelleConnexion();
            try
            {
                d.pvgDemarrerTransaction();
                Req(d, "UPDATE dbo.REQSESSIONAPI SET SE_DERNIEREACTIVITE = GETDATE() WHERE SE_JETONHASH = @H; SELECT 1", ("@H", hash));
                d.pvgTerminerTransaction(false);
            }
            catch (Exception ex)
            {
                try { d.pvgTerminerTransaction(true); } catch { }
                Log.Warn("Mise a jour d'activite de session impossible : " + ex.Message);
            }
        }

        /// <summary>Ferme la session correspondant au jeton (deconnexion).</summary>
        public void Fermer(string jeton)
        {
            if (string.IsNullOrWhiteSpace(jeton)) return;
            string hash = Empreinte(jeton);
            _cache.TryRemove(hash, out _);
            Supprimer(hash, false);
        }

        private void Supprimer(string hash, bool silencieux)
        {
            clsDonnee d = NouvelleConnexion();
            try
            {
                d.pvgDemarrerTransaction();
                AssurerTable(d);
                Req(d, "DELETE FROM dbo.REQSESSIONAPI WHERE SE_JETONHASH = @H; SELECT 1", ("@H", hash));
                d.pvgTerminerTransaction(false);
            }
            catch (Exception ex)
            {
                try { d.pvgTerminerTransaction(true); } catch { }
                if (!silencieux) Log.Warn("Fermeture de session impossible : " + ex.Message);
            }
        }

        // ------------------------------------------------------------------ droits (cote serveur)

        /// <summary>Vrai si le compte (actif) detient le droit (une ligne dans REQUTILISATEURDROIT = droit coche dans sa fiche) : seule regle depuis DEV-11.</summary>
        public bool PossedeDroit(decimal compte, int droit)
        {
            clsDonnee d = NouvelleConnexion();
            try
            {
                d.pvgDemarrerTransaction();
                DataSet ds = Req(d,
                    "SELECT COUNT(*) FROM dbo.REQUTILISATEURDROIT D JOIN dbo.REQCOMPTEUTILISATEUR U ON U.CU_CODECOMPTEUTULISATEUR = D.CU_CODECOMPTEUTULISATEUR " +
                    "WHERE D.CU_CODECOMPTEUTULISATEUR = @C AND D.DP_CODEDROITCOMPTEUTULISATEUR = @D AND U.CU_ACTIF = 'O'",
                    ("@C", compte), ("@D", droit));
                d.pvgTerminerTransaction(true);
                return Convert.ToInt32(ds.Tables[0].Rows[0][0]) > 0;
            }
            catch (Exception ex)
            {
                try { d.pvgTerminerTransaction(true); } catch { }
                Log.Error("Lecture des droits impossible : " + ex.Message);
                return false;
            }
        }

        //04/12/2026 jijo debut : DEV-01, consultation des etapes d'une requete (ancien mode) reservee aux administrateurs et aux operateurs intervenus sur la requete
        /// <summary>
        /// Vrai si le compte est un operateur actif qui peut consulter les etapes de la requete : administrateur local / reseau (type 0002 / 0003),
        /// ou operateur qui a ou a eu une etape sur cette requete (agent en charge ou attribueur).
        /// </summary>
        public bool PeutConsulterEtapes(decimal compte, decimal requete)
        {
            clsDonnee d = NouvelleConnexion();
            try
            {
                d.pvgDemarrerTransaction();
                DataSet ds = Req(d,
                    "SELECT COUNT(*) FROM dbo.REQCOMPTEUTILISATEUR U WHERE U.CU_CODECOMPTEUTULISATEUR = @C AND U.CU_ACTIF = 'O' AND U.TU_CODETYPEUTILISATEUR = '0001' AND (" +
                    "U.NA_CODETYPEUTILISATEUR IN ('0002', '0003') " +
                    "OR EXISTS (SELECT 1 FROM dbo.REQREQUETEETAPE E WHERE E.RQ_CODEREQUETE = @R AND (E.CU_CODECOMPTEUTULISATEURAGENTENCHARGE = @C OR E.AT_ATTRIBUEUR = @C)))",
                    ("@C", compte), ("@R", requete));
                d.pvgTerminerTransaction(true);
                return Convert.ToInt32(ds.Tables[0].Rows[0][0]) > 0;
            }
            catch (Exception ex)
            {
                try { d.pvgTerminerTransaction(true); } catch { }
                Log.Error("Controle d'acces aux etapes impossible : " + ex.Message);
                return false;
            }
        }
        //04/12/2026 jijo fin

        //04/12/2026 jijo debut : confidentialite des consignes (parametre CONSV = « N » : seuls les acteurs concernes voient la consigne d'une etape)
        /// <summary>
        /// Lignes d'etape de la requete dont le compte peut lire la consigne. null = aucune restriction (parametre CONSV different de « N »,
        /// administrateur local / reseau, observateur du circuit) ; sinon l'ensemble des AT_INDEXETAPE ou le compte est agent en charge ou attribueur.
        /// </summary>
        public HashSet<string>? LignesConsigneVisibles(decimal compte, decimal requete)
        {
            clsDonnee d = NouvelleConnexion();
            try
            {
                d.pvgDemarrerTransaction();
                DataSet p = Req(d, "SELECT PP_VALEUR FROM dbo.PARAMETRE WHERE PP_CODEPARAMETRE = 'CONSV' AND SO_CODESOCIETE = '0001'");
                bool masquer = p.Tables[0].Rows.Count > 0 && Convert.ToString(p.Tables[0].Rows[0][0])?.Trim().Equals("N", StringComparison.OrdinalIgnoreCase) == true;
                if (!masquer) { d.pvgTerminerTransaction(true); return null; }
                DataSet a = Req(d, "SELECT COUNT(*) FROM dbo.REQCOMPTEUTILISATEUR WHERE CU_CODECOMPTEUTULISATEUR = @C AND CU_ACTIF = 'O' AND TU_CODETYPEUTILISATEUR = '0001' AND NA_CODETYPEUTILISATEUR IN ('0002', '0003')", ("@C", compte));
                if (Convert.ToInt32(a.Tables[0].Rows[0][0]) > 0) { d.pvgTerminerTransaction(true); return null; }
                try
                {
                    DataSet o = Req(d, "SELECT COUNT(*) FROM dbo.REQCIRCUITROLECOMPTE RC JOIN dbo.REQCIRCUITROLE R ON R.CR_CODE = RC.CR_CODE WHERE RC.CU_CODECOMPTEUTULISATEUR = @C AND R.CR_OBSERVATEUR = 'O'", ("@C", compte));
                    if (Convert.ToInt32(o.Tables[0].Rows[0][0]) > 0) { d.pvgTerminerTransaction(true); return null; }
                }
                catch { /* tables du circuit absentes : pas d'observateur */ }
                var visibles = new HashSet<string>();
                DataSet l = Req(d, "SELECT AT_INDEXETAPE FROM dbo.REQREQUETEETAPE WHERE RQ_CODEREQUETE = @R AND (CU_CODECOMPTEUTULISATEURAGENTENCHARGE = @C OR AT_ATTRIBUEUR = @C)", ("@R", requete), ("@C", compte));
                foreach (DataRow r in l.Tables[0].Rows) visibles.Add(Convert.ToDecimal(r[0]).ToString(System.Globalization.CultureInfo.InvariantCulture));
                d.pvgTerminerTransaction(true);
                return visibles;
            }
            catch (Exception ex)
            {
                try { d.pvgTerminerTransaction(true); } catch { }
                Log.Error("Controle de confidentialite des consignes impossible : " + ex.Message);
                return new HashSet<string>(); // en cas de doute, on masque
            }
        }
        //04/12/2026 jijo fin

        /// <summary>Type de compte (TU_CODETYPEUTILISATEUR : « 0001 » operateur, « 0002 » client) d'un compte existant ; null s'il n'existe pas.</summary>
        public string? TypeCompte(decimal compte)
        {
            clsDonnee d = NouvelleConnexion();
            try
            {
                d.pvgDemarrerTransaction();
                DataSet ds = Req(d, "SELECT TU_CODETYPEUTILISATEUR FROM dbo.REQCOMPTEUTILISATEUR WHERE CU_CODECOMPTEUTULISATEUR = @C", ("@C", compte));
                d.pvgTerminerTransaction(true);
                return ds.Tables[0].Rows.Count == 0 ? null : Convert.ToString(ds.Tables[0].Rows[0][0]);
            }
            catch (Exception ex)
            {
                try { d.pvgTerminerTransaction(true); } catch { }
                Log.Error("Lecture du type de compte impossible : " + ex.Message);
                return null;
            }
        }
    }
}
