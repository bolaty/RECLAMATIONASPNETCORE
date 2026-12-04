using System.Data;
using System.Net;
using System.Net.Mail;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using log4net;
using MgRequeteClients.Tools.Classes;
using Microsoft.Data.SqlClient;

namespace MgRequeteClients.API.Service
{
    #region Modeles d'echange (DEV-07 / MAJ-03)

    /// <summary>Un modele d'e-mail modifiable dans l'ecran Parametres.</summary>
    public class clsModeleEmail
    {
        public string ME_CODEMODELE { get; set; } = "";
        public string ME_LIBELLE { get; set; } = "";
        public string ME_SUJET { get; set; } = "";
        public string ME_CORPS { get; set; } = "";
        public string ME_ACTIF { get; set; } = "O";
        /// <summary>Texte d'origine (bouton « Retablir le texte d'origine »).</summary>
        public string ME_SUJET_DEFAUT { get; set; } = "";
        public string ME_CORPS_DEFAUT { get; set; } = "";
        /// <summary>Variables entre crochets utilisables dans ce modele.</summary>
        public List<string> ME_VARIABLES { get; set; } = new List<string>();
        /// <summary>« CLIENT » ou « ADMIN » : destinataire du modele.</summary>
        public string ME_DESTINATAIRE { get; set; } = "";
    }

    /// <summary>Corps des appels de l'ecran Parametres (e-mails et relances automatiques).</summary>
    public class clsParamNotif
    {
        public string CU_APPELANT { get; set; } = "";
        public List<clsModeleEmail> MODELES { get; set; } = new List<clsModeleEmail>();
        public string REL_ACTIF { get; set; } = "N";     // relances automatiques O / N
        public int? REL_DELAI { get; set; }              // jours de grace apres la date de fin de l'etape
        public int? REL_FREQUENCE { get; set; }          // jours entre deux rappels pour une meme etape
        public int? REL_HEURE { get; set; }              // heure d'envoi (0 a 23)
        public string DELAI_TRAITEMENT { get; set; } = ""; // texte insere a la place de [delai de traitement de la reclamation]
        public MgRequeteClients.DTO.BusinessObjects.clsResultat? clsResultat { get; set; }
    }

    /// <summary>E-mail entierement compose, pret a partir.</summary>
    public class EmailPret
    {
        public string Expediteur { get; set; } = "";
        public string MotDePasse { get; set; } = "";
        public string Destinataire { get; set; } = "";
        public string Sujet { get; set; } = "";
        public string Corps { get; set; } = "";
    }

    #endregion

    /// <summary>
    /// DEV-07 / MAJ-03 : modeles d'e-mails stockes en base (REQMODELEEMAIL), variables entre crochets remplacees a l'envoi,
    /// e-mail aux administrateurs a la fin d'un traitement et relances automatiques des etapes en retard.
    /// Les methodes "Preparer..." lisent la base avec le clsDonnee fourni (donc dans la transaction de l'appelant) ;
    /// l'envoi SMTP se fait ensuite en arriere-plan (DEV-10) : un probleme d'e-mail n'annule jamais l'operation metier.
    /// </summary>
    public class NotificationsEmailService
    {
        private static readonly ILog Log = LogManager.GetLogger(MethodBase.GetCurrentMethod()!.DeclaringType);

        public const string ACCUSE = "ACCUSE";         // client : accuse de reception (creation de la requete)
        public const string TRAITEMENT = "TRAITEMENT"; // client : traitement en cours (premiere attribution)
        public const string FIN = "FIN";               // client : requete traitee (cloture)
        public const string ADMINFIN = "ADMINFIN";     // administrateurs : un agent a termine son etape
        public const string RELANCE = "RELANCE";       // administrateurs et agent : etape en retard
        public const string CIRCUIT = "CIRCUIT";       //03/12/2026 jijo DEV-02 : circuit de traitement, action attendue du destinataire de l'etape
        public const string CIRCUITNR = "CIRCUITNR";   //04/12/2026 jijo DEV-02 : requete jugee non recevable, complement attendu du Charge
        public const string CIRCUITRES = "CIRCUITRES"; //04/12/2026 jijo DEV-02 : resultat de la requete disponible pour le Charge
        public const string CIRCUITCOM = "CIRCUITCOM"; //04/12/2026 jijo DEV-08 : commentaire adresse a un acteur du circuit

        private const string V_NOM = "[nom du client]";
        private const string V_DATE = "[date de réclamation]";
        private const string V_NUM = "[n° de la réclamation]";
        private const string V_DELAI = "[délai de traitement de la réclamation]";
        private const string V_LIEN = "[lien du site]";
        private const string V_LOGIN = "[login du client]";            // acces du client pour suivre sa requete (modeles client seulement)
        private const string V_MDP = "[mot de passe du client]";
        private const string V_ETAPE = "[étape]";
        private const string V_DESC = "[description de l'étape]";
        private const string V_AGENT = "[agent]";
        private const string V_FIN = "[date de fin de traitement]";
        private const string V_RETARD = "[jours de retard]";

        private sealed class DefModele
        {
            public string Code = "", Destinataire = "", Libelle = "", Sujet = "", Corps = "";
            public string[] Variables = Array.Empty<string>();
        }

        // Textes d'origine : les trois modeles client reprennent l'annexe de l'observation n°8 (sans « delai de validite du lien »,
        // ecarte par l'utilisateur : le client peut se connecter a tout moment).
        private static readonly string[] VARIABLES_CLIENT = new[] { V_NOM, V_DATE, V_NUM, V_DELAI, V_LIEN, V_LOGIN, V_MDP };

        // Premier texte d'origine de l'accuse de reception (sans les acces du client) : s'il n'a pas ete modifie, il est remplace par le texte actuel.
        private const string ACCUSE_CORPS_V1 = "Cher(e) " + V_NOM + ", nous vous confirmons la réception de votre réclamation faite le " + V_DATE + " sous le numéro de référence " + V_NUM + ". Nous vous informerons dans un délai de " + V_DELAI + " d’une solution ou d’une mise à jour. Nous tenons à vous remercier d’avoir fait appel à nos services bancaires.";

        private static readonly DefModele[] Defauts = new[]
        {
            new DefModele {
                Code = ACCUSE, Destinataire = "CLIENT", Libelle = "Accusé de réception (envoyé au client à l'enregistrement de sa réclamation)",
                Sujet = "Accusé de réception de votre réclamation",
                Corps = "Cher(e) " + V_NOM + ", nous vous confirmons la réception de votre réclamation faite le " + V_DATE + " sous le numéro de référence " + V_NUM + ". Nous vous informerons dans un délai de " + V_DELAI + " d’une solution ou d’une mise à jour. Pour suivre l’état de votre réclamation, connectez-vous sur " + V_LIEN + " avec votre login : " + V_LOGIN + " et votre mot de passe : " + V_MDP + ". Nous tenons à vous remercier d’avoir fait appel à nos services bancaires.",
                Variables = VARIABLES_CLIENT },
            new DefModele {
                Code = TRAITEMENT, Destinataire = "CLIENT", Libelle = "Pendant le traitement (envoyé au client à la première attribution de sa réclamation à un agent)",
                Sujet = "Votre réclamation est en cours de traitement",
                Corps = "Cher(e) " + V_NOM + ", suite à votre réclamation faite auprès de GES-CI sous le numéro de référence " + V_NUM + ", nous tenons à vous assurer que nous traitons activement le problème et que nous vous tiendrons informé(e) des progrès réalisés. Nous vous remercions d’avoir effectué votre opération bancaire avec nous.",
                Variables = VARIABLES_CLIENT },
            new DefModele {
                Code = FIN, Destinataire = "CLIENT", Libelle = "Après le traitement (envoyé au client quand sa réclamation est clôturée)",
                Sujet = "Votre réclamation a été traitée",
                Corps = "Cher(e) " + V_NOM + ", votre réclamation référence " + V_NUM + " a été traitée. Merci d’indiquer votre satisfaction via ce lien " + V_LIEN + ". GES-CI vous remercie pour votre confiance.",
                Variables = VARIABLES_CLIENT },
            new DefModele {
                Code = ADMINFIN, Destinataire = "ADMIN", Libelle = "Fin de traitement d'une étape (envoyé à tous les administrateurs)",
                Sujet = "Fin de traitement d'une étape - réclamation n° " + V_NUM,
                Corps = "Bonjour,\r\n\r\nL'agent " + V_AGENT + " a terminé le traitement de l'étape « " + V_ETAPE + " » de la réclamation n° " + V_NUM + " (client : " + V_NOM + ").\r\n\r\nDescription de l'étape : " + V_DESC + "\r\nDate de fin de traitement prévue : " + V_FIN + "\r\n\r\nConsultez la réclamation via ce lien : " + V_LIEN,
                Variables = new[] { V_NUM, V_NOM, V_ETAPE, V_DESC, V_AGENT, V_FIN, V_LIEN } },
            new DefModele {
                Code = RELANCE, Destinataire = "ADMIN", Libelle = "Relance d'une étape en retard (envoyée à l'agent concerné et à tous les administrateurs)",
                Sujet = "Relance : étape en retard - réclamation n° " + V_NUM,
                Corps = "Bonjour,\r\n\r\nL'étape « " + V_ETAPE + " » de la réclamation n° " + V_NUM + " (client : " + V_NOM + "), confiée à " + V_AGENT + ", n'est pas terminée alors que sa date de fin de traitement (" + V_FIN + ") est dépassée de " + V_RETARD + " jour(s).\r\n\r\nDescription de l'étape : " + V_DESC + "\r\n\r\nMerci de la traiter ou de revoir son délai : " + V_LIEN,
                Variables = new[] { V_NUM, V_NOM, V_ETAPE, V_DESC, V_AGENT, V_FIN, V_RETARD, V_LIEN } },
            //03/12/2026 jijo
            new DefModele {
                Code = CIRCUIT, Destinataire = "ADMIN", Libelle = "Circuit de traitement : une action est attendue (envoyé à la personne à qui l'étape est confiée, quand le circuit est activé)",
                Sujet = "Circuit de traitement : une action est attendue - réclamation n° " + V_NUM,
                Corps = "Bonjour,\r\n\r\nUne action est attendue de votre part sur la réclamation n° " + V_NUM + " (client : " + V_NOM + ").\r\n\r\nÉtape : « " + V_ETAPE + " », confiée à " + V_AGENT + ".\r\nConsigne ou commentaire : " + V_DESC + "\r\nDate de fin de traitement prévue : " + V_FIN + "\r\n\r\nConnectez-vous pour la traiter : " + V_LIEN,
                Variables = new[] { V_NUM, V_NOM, V_ETAPE, V_DESC, V_AGENT, V_FIN, V_LIEN } },
            //03/12/2026 jijo
            //04/12/2026 jijo debut
            new DefModele {
                Code = CIRCUITNR, Destinataire = "ADMIN", Libelle = "Circuit de traitement : requête non recevable (envoyé au chargé de réclamation, qui doit apporter un complément)",
                Sujet = "Réclamation non recevable : un complément est attendu - réclamation n° " + V_NUM,
                Corps = "Bonjour,\r\n\r\nLa réclamation n° " + V_NUM + " (client : " + V_NOM + ") a été jugée non recevable par " + V_AGENT + ".\r\nMotif : " + V_DESC + "\r\n\r\nMerci d'apporter un complément d'information et de la renvoyer au responsable pour une nouvelle analyse : " + V_LIEN,
                Variables = new[] { V_NUM, V_NOM, V_ETAPE, V_DESC, V_AGENT, V_FIN, V_LIEN } },
            new DefModele {
                Code = CIRCUITRES, Destinataire = "ADMIN", Libelle = "Circuit de traitement : résultat disponible (envoyé au chargé de réclamation quand la requête est clôturée)",
                Sujet = "Résultat de la réclamation n° " + V_NUM + " disponible",
                Corps = "Bonjour,\r\n\r\nLe traitement de la réclamation n° " + V_NUM + " (client : " + V_NOM + ") est terminé et a été validé.\r\nRésultat : " + V_DESC + "\r\n\r\nMerci d'en prendre connaissance depuis l'écran « Circuit » : " + V_LIEN,
                Variables = new[] { V_NUM, V_NOM, V_ETAPE, V_DESC, V_AGENT, V_FIN, V_LIEN } },
            //04/12/2026 jijo : DEV-08 - commentaire adresse a un acteur du circuit
            new DefModele {
                Code = CIRCUITCOM, Destinataire = "ADMIN", Libelle = "Circuit de traitement : commentaire reçu (envoyé à l'acteur à qui un commentaire est adressé)",
                Sujet = "Nouveau commentaire - réclamation n° " + V_NUM,
                Corps = "Bonjour,\r\n\r\nUn commentaire vous est adressé sur la réclamation n° " + V_NUM + " (client : " + V_NOM + ").\r\nÉtape concernée : « " + V_ETAPE + " ».\r\nCommentaire : " + V_DESC + "\r\n\r\nConsultez la requête depuis l'écran « Circuit » : " + V_LIEN,
                Variables = new[] { V_NUM, V_NOM, V_ETAPE, V_DESC, V_AGENT, V_FIN, V_LIEN } },
            //04/12/2026 jijo fin
        };

        private const string DELAI_TRAITEMENT_DEFAUT = "5 jours ouvrés";

        private readonly IConfiguration _configuration;
        private static bool _initialise;
        private static readonly object _verrou = new object();

        public NotificationsEmailService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        private bool Simulation => string.Equals(_configuration["Notifications:Simulation"], "true", StringComparison.OrdinalIgnoreCase);

        /// <summary>Connexion neuve (hors transaction) pour la tache de relance et l'ecran Parametres.</summary>
        public clsDonnee NouvelleConnexion()
        {
            var d = new clsDonnee(_configuration);
            d.vogCleCryptage = _configuration.GetSection("ApiEndpoints:OE_D").Value ?? string.Empty;
            d.vogUtilisateur = _configuration.GetSection("ApiEndpoints:OE_X").Value ?? string.Empty;
            return d;
        }

        // ------------------------------------------------------------------ outils base

        private static DataSet Req(clsDonnee d, string sql, params (string Nom, object? Valeur)[] p)
        {
            var cmd = new SqlCommand(sql, d.vogObjetConnexionLocal, d.vogObjetTransactionLocal);
            return d.pvgRemplirDataset(cmd, p.Select(x => x.Nom).ToArray(), p.Select(x => x.Valeur ?? DBNull.Value).ToArray(), true);
        }

        private static string Texte(DataRow r, string col) => r[col] == DBNull.Value ? "" : (r[col].ToString() ?? "");

        private static string LireParametre(clsDonnee d, string code, string defaut)
        {
            DataSet ds = Req(d, "SELECT PP_VALEUR FROM dbo.PARAMETRE WHERE PP_CODEPARAMETRE = @C AND SO_CODESOCIETE = '0001'", ("@C", code));
            if (ds.Tables[0].Rows.Count == 0) return defaut;
            string v = Texte(ds.Tables[0].Rows[0], "PP_VALEUR").Trim();
            return v.Length == 0 ? defaut : v;
        }

        private static void EcrireParametre(clsDonnee d, string code, string libelle, string valeur)
        {
            Req(d,
                "IF EXISTS (SELECT 1 FROM dbo.PARAMETRE WHERE PP_CODEPARAMETRE = @C AND SO_CODESOCIETE = '0001') " +
                "UPDATE dbo.PARAMETRE SET PP_VALEUR = @V WHERE PP_CODEPARAMETRE = @C AND SO_CODESOCIETE = '0001' " +
                "ELSE INSERT INTO dbo.PARAMETRE (PP_CODEPARAMETRE, SO_CODESOCIETE, PP_LIBELLE, PP_BORNEMIN, PP_BORNEMAX, PP_MONTANTMINI, PP_MONTANTMAXI, PP_TAUX, PP_MONTANT, PP_VALEUR, PL_CODENUMCOMPTE, PP_AFFICHER) " +
                "VALUES (@C, '0001', @L, 0, 0, 0, 0, 0, 0, @V, 0, 'N')",
                ("@C", code), ("@L", libelle), ("@V", valeur));
        }

        /// <summary>Cree les modeles manquants avec le texte d'origine (une seule fois par demarrage de l'API).</summary>
        private static void AssurerModeles(clsDonnee d)
        {
            if (_initialise) return;
            lock (_verrou)
            {
                if (_initialise) return;
                foreach (DefModele m in Defauts)
                {
                    Req(d,
                        "IF NOT EXISTS (SELECT 1 FROM dbo.REQMODELEEMAIL WHERE ME_CODEMODELE = @C) " +
                        "INSERT INTO dbo.REQMODELEEMAIL (ME_CODEMODELE, ME_LIBELLE, ME_SUJET, ME_CORPS, ME_ACTIF) VALUES (@C, @L, @S, @B, 'O')",
                        ("@C", m.Code), ("@L", m.Libelle), ("@S", m.Sujet), ("@B", m.Corps));
                }
                // accuse de reception : on ajoute le lien et les acces du client au texte d'origine, s'il n'a pas ete modifie par un administrateur
                Req(d,
                    "UPDATE dbo.REQMODELEEMAIL SET ME_CORPS = @N, ME_DATEMODIF = GETDATE() WHERE ME_CODEMODELE = @C AND ME_CORPS = @A",
                    ("@C", ACCUSE), ("@N", Defaut(ACCUSE)!.Corps), ("@A", ACCUSE_CORPS_V1));
                _initialise = true;
            }
        }

        private static DefModele? Defaut(string code) => Defauts.FirstOrDefault(m => m.Code == code);

        private static clsModeleEmail? LireModele(clsDonnee d, string code)
        {
            AssurerModeles(d);
            DataSet ds = Req(d, "SELECT ME_CODEMODELE, ME_LIBELLE, ME_SUJET, ME_CORPS, ME_ACTIF FROM dbo.REQMODELEEMAIL WHERE ME_CODEMODELE = @C", ("@C", code));
            if (ds.Tables[0].Rows.Count == 0) return null;
            DataRow r = ds.Tables[0].Rows[0];
            return new clsModeleEmail
            {
                ME_CODEMODELE = Texte(r, "ME_CODEMODELE"),
                ME_LIBELLE = Texte(r, "ME_LIBELLE"),
                ME_SUJET = Texte(r, "ME_SUJET"),
                ME_CORPS = Texte(r, "ME_CORPS"),
                ME_ACTIF = Texte(r, "ME_ACTIF")
            };
        }

        // ------------------------------------------------------------------ variables

        /// <summary>Remplace chaque variable entre crochets par sa valeur (sans tenir compte des majuscules).</summary>
        public static string Remplir(string texte, Dictionary<string, string> variables)
        {
            foreach (var v in variables)
                texte = Regex.Replace(texte, Regex.Escape(v.Key), v.Value.Replace("$", "$$"), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            return texte;
        }

        private static string Date(object? valeur)
        {
            if (valeur == null || valeur == DBNull.Value) return "";
            DateTime dt = Convert.ToDateTime(valeur);
            return dt.Year <= 1900 ? "" : dt.ToString("dd/MM/yyyy");
        }

        // ------------------------------------------------------------------ expediteur et envoi

        /// <summary>Adresse d'expedition de l'agence ; a defaut (agence sans e-mail, ex. nouvelles agences) celle de l'agence de reference.</summary>
        public static (string Adresse, string MotDePasse) Expediteur(clsDonnee d, string agence) //03/12/2026 jijo DEV-11 : private -> public (utilise aussi par les anciens envois)
        {
            const string sql = "SELECT CAST(DECRYPTBYPASSPHRASE(@K, AG_EMAIL) AS varchar(150)) AS ADRESSE, CAST(DECRYPTBYPASSPHRASE(@K, AG_EMAILMOTDEPASSE) AS varchar(150)) AS MDP FROM dbo.AGENCE ";
            foreach (string filtre in new[] { "WHERE AG_CODEAGENCE = @A", "WHERE AG_REFERENCE = 'O' ORDER BY AG_CODEAGENCE" })
            {
                DataSet ds = Req(d, sql + filtre, ("@K", d.vogCleCryptage), ("@A", int.TryParse(agence, out int a) ? a : 0));
                foreach (DataRow r in ds.Tables[0].Rows)
                {
                    string adr = Texte(r, "ADRESSE").Trim(), mdp = Texte(r, "MDP").Trim();
                    if (adr.Length > 0 && mdp.Length > 0) return (adr, mdp);
                }
            }
            return ("", "");
        }

        /// <summary>03/12/2026 jijo DEV-11 : adresse d'expedition jamais vide. Une adresse vide faisait lever "The value cannot be an empty string. (Parameter 'from')" a la construction du MailMessage et annulait toute l'operation (ex. creation d'un operateur d'une agence sans e-mail) ; l'envoi echoue alors seulement en arriere-plan (journalise).</summary>
        public static string AdresseOuNeutre(string adresse)
        {
            return string.IsNullOrWhiteSpace(adresse) ? "noreply@invalid.local" : adresse;
        }

        /// <summary>Envoie les e-mails en arriere-plan (ou les journalise seulement si Notifications:Simulation = true).</summary>
        public void Expedier(IEnumerable<EmailPret> emails)
        {
            foreach (EmailPret e in emails)
            {
                try
                {
                    if (Simulation)
                    {
                        Log.Warn("SIMULATION e-mail vers " + e.Destinataire + " | " + e.Sujet + " | " + e.Corps.Replace("\r\n", " / "));
                        continue;
                    }
                    if (e.Expediteur.Length == 0 || e.MotDePasse.Length == 0)
                    {
                        Log.Warn("E-mail non envoye vers " + e.Destinataire + " : aucune adresse d'expedition configuree (AG_EMAIL / AG_EMAILMOTDEPASSE).");
                        continue;
                    }
                    string hote = _configuration["Smtp:Host"] ?? "smtp.gmail.com";
                    int port = int.TryParse(_configuration["Smtp:Port"], out int p) ? p : 587;
                    var message = new MailMessage(e.Expediteur, e.Destinataire, e.Sujet, e.Corps) { BodyEncoding = Encoding.UTF8, SubjectEncoding = Encoding.UTF8 };
                    var client = new SmtpClient(hote, port)
                    {
                        UseDefaultCredentials = false,
                        Credentials = new NetworkCredential(e.Expediteur, e.MotDePasse),
                        EnableSsl = true
                    };
                    clsEnvoiNotification.EnvoyerEmailEnArrierePlan(client, message);
                }
                catch (Exception ex)
                {
                    Log.Error("Preparation de l'envoi d'e-mail en echec (" + e.Destinataire + ") : ", ex);
                }
            }
        }

        // ------------------------------------------------------------------ e-mails au client (MAJ-03)

        /// <summary>Compose l'e-mail client d'un des trois modeles (ACCUSE, TRAITEMENT, FIN) ; null si le modele est desactive ou si le client n'a pas d'e-mail.</summary>
        public EmailPret? PreparerEmailClient(clsDonnee d, string codeModele, string codeRequete)
        {
            clsModeleEmail? modele = LireModele(d, codeModele);
            if (modele == null || modele.ME_ACTIF != "O") return null;

            DataSet ds = Req(d,
                "SELECT R.RQ_CODEREQUETE, R.RQ_DATESAISIEREQUETE, U.CU_NOMUTILISATEUR, U.CU_EMAIL, U.AG_CODEAGENCE, U.CU_LOGIN, U.CU_MOTDEPASSE " +
                "FROM dbo.REQREQUETE R JOIN dbo.FT_REQCOMPTEUTILISATEUR(@K) U ON CONVERT(decimal(35,0), U.CU_CODECOMPTEUTULISATEUR) = R.CU_CODECOMPTEUTULISATEUR " +
                "WHERE R.RQ_CODEREQUETE = @R", ("@K", d.vogCleCryptage), ("@R", codeRequete));
            if (ds.Tables[0].Rows.Count == 0) return null;
            DataRow r = ds.Tables[0].Rows[0];
            string email = Texte(r, "CU_EMAIL").Trim();
            if (!email.Contains('@')) return null;

            string nom = Texte(r, "CU_NOMUTILISATEUR").Trim();
            var vars = new Dictionary<string, string>
            {
                { V_NOM, nom.Length > 0 ? nom : "client" },
                { V_DATE, Date(r["RQ_DATESAISIEREQUETE"]) },
                { V_NUM, Texte(r, "RQ_CODEREQUETE") },
                { V_DELAI, LireParametre(d, "DLTRT", DELAI_TRAITEMENT_DEFAUT) },
                { V_LIEN, LireParametre(d, "URLPC", "") },
                { V_LOGIN, Texte(r, "CU_LOGIN").Trim() },
                { V_MDP, Texte(r, "CU_MOTDEPASSE").Trim() }
            };
            var exp = Expediteur(d, Texte(r, "AG_CODEAGENCE"));
            return new EmailPret
            {
                Expediteur = exp.Adresse, MotDePasse = exp.MotDePasse, Destinataire = email,
                Sujet = Remplir(modele.ME_SUJET, vars), Corps = Remplir(modele.ME_CORPS, vars)
            };
        }

        /// <summary>Premiere attribution de la requete ? (une seule etape existe apres l'insertion en cours)</summary>
        public static bool EstPremiereEtape(clsDonnee d, string codeRequete)
        {
            DataSet ds = Req(d, "SELECT COUNT(*) FROM dbo.REQREQUETEETAPE WHERE RQ_CODEREQUETE = @R", ("@R", codeRequete));
            return Convert.ToInt32(ds.Tables[0].Rows[0][0]) == 1;
        }

        // ------------------------------------------------------------------ e-mails aux administrateurs (DEV-07)

        private sealed class DonneesEtape
        {
            public string Index = "", Agence = "", CodeRequete = "", Etape = "", Description = "", Agent = "", AgentEmail = "", Client = "";
            public DateTime Fin;
            public int Retard;
        }

        private const string SQL_ETAPE =
            "SELECT E.AT_INDEXETAPE, E.AG_CODEAGENCE, E.RQ_CODEREQUETE, E.AT_DATEFINTRAITEMENTETAPE, " +
            "CAST(DECRYPTBYPASSPHRASE(@K, E.AT_DESCRIPTION) AS varchar(1000)) AS AT_DESCRIPTION, " +
            "(SELECT TOP 1 P.RE_LIBELLEETAPE FROM dbo.REQREQUETEPARETAPE P WHERE P.RE_CODEETAPE = E.RE_CODEETAPE) AS ETAPE, " +
            "(SELECT TOP 1 A.CU_NOMUTILISATEUR FROM dbo.FT_REQCOMPTEUTILISATEUR(@K) A WHERE CONVERT(decimal(35,0), A.CU_CODECOMPTEUTULISATEUR) = E.CU_CODECOMPTEUTULISATEURAGENTENCHARGE) AS AGENT, " +
            "(SELECT TOP 1 A.CU_EMAIL FROM dbo.FT_REQCOMPTEUTILISATEUR(@K) A WHERE CONVERT(decimal(35,0), A.CU_CODECOMPTEUTULISATEUR) = E.CU_CODECOMPTEUTULISATEURAGENTENCHARGE) AS AGENT_EMAIL, " +
            "(SELECT TOP 1 C.CU_NOMUTILISATEUR FROM dbo.REQREQUETE R JOIN dbo.FT_REQCOMPTEUTILISATEUR(@K) C ON CONVERT(decimal(35,0), C.CU_CODECOMPTEUTULISATEUR) = R.CU_CODECOMPTEUTULISATEUR WHERE R.RQ_CODEREQUETE = E.RQ_CODEREQUETE) AS CLIENT, " +
            "DATEDIFF(day, E.AT_DATEFINTRAITEMENTETAPE, CAST(GETDATE() AS date)) AS RETARD ";

        private static DonneesEtape LireEtape(DataRow r) => new DonneesEtape
        {
            Index = Texte(r, "AT_INDEXETAPE"),
            Agence = Texte(r, "AG_CODEAGENCE"),
            CodeRequete = Texte(r, "RQ_CODEREQUETE"),
            Etape = Texte(r, "ETAPE").Trim(),
            Description = Texte(r, "AT_DESCRIPTION").Trim(),
            Agent = Texte(r, "AGENT").Trim(),
            AgentEmail = Texte(r, "AGENT_EMAIL").Trim(),
            Client = Texte(r, "CLIENT").Trim(),
            Fin = r["AT_DATEFINTRAITEMENTETAPE"] == DBNull.Value ? new DateTime(1900, 1, 1) : Convert.ToDateTime(r["AT_DATEFINTRAITEMENTETAPE"]),
            Retard = r["RETARD"] == DBNull.Value ? 0 : Convert.ToInt32(r["RETARD"])
        };

        /// <summary>Adresses e-mail de tous les administrateurs actifs (ADMIN LOCAL et ADMIN RESEAU), sans doublon.</summary>
        private static List<string> EmailsAdministrateurs(clsDonnee d)
        {
            DataSet ds = Req(d,
                "SELECT CU_EMAIL FROM dbo.FT_REQCOMPTEUTILISATEUR(@K) WHERE TU_CODETYPEUTILISATEUR = '0001' AND NA_CODETYPEUTILISATEUR IN ('0002', '0003') AND CU_ACTIF = 'O'",
                ("@K", d.vogCleCryptage));
            return ds.Tables[0].Rows.Cast<DataRow>().Select(r => Texte(r, "CU_EMAIL").Trim()).Where(e => e.Contains('@'))
                .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        private List<EmailPret> ComposerPourAdmins(clsDonnee d, clsModeleEmail modele, DonneesEtape e, IEnumerable<string> destinataires)
        {
            var vars = new Dictionary<string, string>
            {
                { V_NUM, e.CodeRequete },
                { V_NOM, e.Client.Length > 0 ? e.Client : "(non renseigné)" },
                { V_ETAPE, e.Etape },
                { V_DESC, e.Description },
                { V_AGENT, e.Agent.Length > 0 ? e.Agent : "(non renseigné)" },
                { V_FIN, e.Fin.Year <= 1900 ? "" : e.Fin.ToString("dd/MM/yyyy") },
                { V_RETARD, e.Retard.ToString() },
                { V_LIEN, LireParametre(d, "URLPO", "") }
            };
            var exp = Expediteur(d, e.Agence);
            string sujet = Remplir(modele.ME_SUJET, vars), corps = Remplir(modele.ME_CORPS, vars);
            return destinataires.Select(dest => new EmailPret { Expediteur = exp.Adresse, MotDePasse = exp.MotDePasse, Destinataire = dest, Sujet = sujet, Corps = corps }).ToList();
        }

        /// <summary>E-mail aux administrateurs quand un agent termine le traitement d'une etape.</summary>
        public List<EmailPret> PreparerEmailsFinTraitement(clsDonnee d, string indexEtape)
        {
            clsModeleEmail? modele = LireModele(d, ADMINFIN);
            if (modele == null || modele.ME_ACTIF != "O") return new List<EmailPret>();
            DataSet ds = Req(d, SQL_ETAPE + "FROM dbo.REQREQUETEETAPE E WHERE E.AT_INDEXETAPE = @I", ("@K", d.vogCleCryptage), ("@I", indexEtape));
            if (ds.Tables[0].Rows.Count == 0) return new List<EmailPret>();
            return ComposerPourAdmins(d, modele, LireEtape(ds.Tables[0].Rows[0]), EmailsAdministrateurs(d));
        }

        //03/12/2026 jijo
        /// <summary>DEV-02 : e-mail « une action est attendue » au destinataire d'une etape du circuit ; null si le modele est desactive ou l'adresse invalide.
        /// <paramref name="texte"/> remplace [description de l'etape] quand il est renseigne (commentaire de l'acteur precedent).</summary>
        public EmailPret? PreparerEmailCircuit(clsDonnee d, string indexEtape, string emailDestinataire, string? texte, string codeModele = CIRCUIT) //04/12/2026 jijo DEV-02 : modele au choix (CIRCUIT par defaut)
        {
            clsModeleEmail? modele = LireModele(d, codeModele); //04/12/2026 jijo (etait : LireModele(d, CIRCUIT))
            if (modele == null || modele.ME_ACTIF != "O" || !(emailDestinataire ?? "").Contains('@')) return null;
            DataSet ds = Req(d, SQL_ETAPE + "FROM dbo.REQREQUETEETAPE E WHERE E.AT_INDEXETAPE = @I", ("@K", d.vogCleCryptage), ("@I", indexEtape));
            if (ds.Tables[0].Rows.Count == 0) return null;
            DonneesEtape e = LireEtape(ds.Tables[0].Rows[0]);
            if (!string.IsNullOrWhiteSpace(texte)) e.Description = texte.Trim();
            return ComposerPourAdmins(d, modele, e, new[] { emailDestinataire.Trim() }).FirstOrDefault();
        }
        //03/12/2026 jijo

        //04/12/2026 jijo debut : DEV-08 - e-mail « commentaire recu » ; si la requete n'est pas encore orientee (aucune etape), il est compose a partir de la requete seule
        public EmailPret? PreparerEmailCommentaire(clsDonnee d, string codeRequete, string? indexEtape, string emailDestinataire, string texte)
        {
            if (!string.IsNullOrEmpty(indexEtape)) return PreparerEmailCircuit(d, indexEtape, emailDestinataire, texte, CIRCUITCOM);
            clsModeleEmail? modele = LireModele(d, CIRCUITCOM);
            if (modele == null || modele.ME_ACTIF != "O" || !(emailDestinataire ?? "").Contains('@')) return null;
            DataSet ds = Req(d,
                "SELECT R.RQ_CODEREQUETE, " +
                "(SELECT TOP 1 C.CU_NOMUTILISATEUR FROM dbo.FT_REQCOMPTEUTILISATEUR(@K) C WHERE CONVERT(decimal(35,0), C.CU_CODECOMPTEUTULISATEUR) = R.CU_CODECOMPTEUTULISATEUR) AS CLIENT, " +
                "(SELECT TOP 1 C.AG_CODEAGENCE FROM dbo.FT_REQCOMPTEUTILISATEUR(@K) C WHERE CONVERT(decimal(35,0), C.CU_CODECOMPTEUTULISATEUR) = R.CU_CODECOMPTEUTULISATEUR) AS AGENCE " +
                "FROM dbo.REQREQUETE R WHERE R.RQ_CODEREQUETE = @R", ("@K", d.vogCleCryptage), ("@R", codeRequete));
            if (ds.Tables[0].Rows.Count == 0) return null;
            DataRow r = ds.Tables[0].Rows[0];
            var e = new DonneesEtape { CodeRequete = Texte(r, "RQ_CODEREQUETE"), Client = Texte(r, "CLIENT").Trim(), Agence = Texte(r, "AGENCE").Trim(), Etape = "pas encore orientée", Description = texte.Trim(), Fin = new DateTime(1900, 1, 1) };
            return ComposerPourAdmins(d, modele, e, new[] { emailDestinataire.Trim() }).FirstOrDefault();
        }
        //04/12/2026 jijo fin

        // ------------------------------------------------------------------ relances automatiques (DEV-07)

        public bool RelancesActives(clsDonnee d) => LireParametre(d, "RLACT", "N") == "O";

        public int HeureRelances(clsDonnee d) => int.TryParse(LireParametre(d, "RLHEU", "8"), out int h) && h >= 0 && h <= 23 ? h : 8;

        /// <summary>
        /// Relance les etapes ouvertes dont la date de fin est depassee (de plus de RLDEL jours), tout au plus une fois tous les RLFRQ jours par etape.
        /// Destinataires : l'agent en charge et tous les administrateurs. Renvoie le nombre d'etapes relancees.
        /// </summary>
        public int ExecuterRelances(clsDonnee d)
        {
            clsModeleEmail? modele = LireModele(d, RELANCE);
            if (modele == null || modele.ME_ACTIF != "O") return 0;

            int delai = int.TryParse(LireParametre(d, "RLDEL", "0"), out int x) && x >= 0 ? x : 0;
            int frequence = int.TryParse(LireParametre(d, "RLFRQ", "1"), out int f) && f >= 1 ? f : 1;

            DataSet ds = Req(d,
                SQL_ETAPE +
                "FROM dbo.REQREQUETEETAPE E " +
                "JOIN dbo.REQREQUETE Q ON Q.RQ_CODEREQUETE = E.RQ_CODEREQUETE " +
                "LEFT JOIN dbo.REQRELANCEAUTO L ON L.AT_INDEXETAPE = E.AT_INDEXETAPE " +
                "WHERE E.AT_DATECLOTUREETAPE = '19000101' AND E.AT_DATEFINTRAITEMENTETAPE > '19000101' " +
                "AND Q.RQ_DATECLOTUREREQUETE = '19000101' " +
                "AND DATEDIFF(day, E.AT_DATEFINTRAITEMENTETAPE, CAST(GETDATE() AS date)) > @DELAI " +
                "AND (L.AT_INDEXETAPE IS NULL OR DATEDIFF(day, L.RL_DATEDERNIERENVOI, CAST(GETDATE() AS date)) >= @FREQ) " +
                "ORDER BY E.AT_INDEXETAPE",
                ("@K", d.vogCleCryptage), ("@DELAI", delai), ("@FREQ", frequence));

            List<string> admins = EmailsAdministrateurs(d);
            int nb = 0;
            foreach (DataRow row in ds.Tables[0].Rows)
            {
                DonneesEtape e = LireEtape(row);
                var destinataires = new List<string>(admins);
                if (e.AgentEmail.Contains('@')) destinataires.Add(e.AgentEmail);
                destinataires = destinataires.Distinct(StringComparer.OrdinalIgnoreCase).ToList();

                Expedier(ComposerPourAdmins(d, modele, e, destinataires));
                Req(d,
                    "IF EXISTS (SELECT 1 FROM dbo.REQRELANCEAUTO WHERE AT_INDEXETAPE = @I) " +
                    "UPDATE dbo.REQRELANCEAUTO SET RL_DATEDERNIERENVOI = GETDATE(), RL_NOMBREENVOIS = RL_NOMBREENVOIS + 1 WHERE AT_INDEXETAPE = @I " +
                    "ELSE INSERT INTO dbo.REQRELANCEAUTO (AT_INDEXETAPE, RL_DATEDERNIERENVOI, RL_NOMBREENVOIS) VALUES (@I, GETDATE(), 1)",
                    ("@I", e.Index));
                nb++;
            }
            if (nb > 0) Log.Info("Relances automatiques : " + nb + " etape(s) relancee(s).");
            return nb;
        }

        // ------------------------------------------------------------------ ecran Parametres (administrateurs)

        private static MgRequeteClients.DTO.BusinessObjects.clsResultat Resultat(bool ok, string message, string code = "")
        {
            return new MgRequeteClients.DTO.BusinessObjects.clsResultat
            {
                SL_RESULTAT = ok ? "TRUE" : "FALSE",
                SL_CODEMESSAGE = string.IsNullOrEmpty(code) ? (ok ? "SUCCESS" : "GNE0001") : code,
                SL_MESSAGE = message
            };
        }

        private static bool EstAdministrateur(clsDonnee d, string appelant)
        {
            if (!decimal.TryParse(appelant, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out decimal cu)) return false;
            DataSet ds = Req(d,
                "SELECT COUNT(*) FROM dbo.REQCOMPTEUTILISATEUR WHERE CU_CODECOMPTEUTULISATEUR = @C AND TU_CODETYPEUTILISATEUR = '0001' AND NA_CODETYPEUTILISATEUR IN ('0002', '0003') AND CU_ACTIF = 'O'",
                ("@C", cu));
            return Convert.ToInt32(ds.Tables[0].Rows[0][0]) > 0;
        }

        private static clsParamNotif Lire(clsDonnee d)
        {
            AssurerModeles(d);
            var rep = new clsParamNotif();
            foreach (DefModele def in Defauts)
            {
                clsModeleEmail? m = LireModele(d, def.Code);
                if (m == null) continue;
                m.ME_LIBELLE = def.Libelle;
                m.ME_SUJET_DEFAUT = def.Sujet;
                m.ME_CORPS_DEFAUT = def.Corps;
                m.ME_VARIABLES = def.Variables.ToList();
                m.ME_DESTINATAIRE = def.Destinataire;
                rep.MODELES.Add(m);
            }
            rep.REL_ACTIF = LireParametre(d, "RLACT", "N") == "O" ? "O" : "N";
            rep.REL_DELAI = int.TryParse(LireParametre(d, "RLDEL", "0"), out int a) ? a : 0;
            rep.REL_FREQUENCE = int.TryParse(LireParametre(d, "RLFRQ", "1"), out int b) ? b : 1;
            rep.REL_HEURE = int.TryParse(LireParametre(d, "RLHEU", "8"), out int c) ? c : 8;
            rep.DELAI_TRAITEMENT = LireParametre(d, "DLTRT", DELAI_TRAITEMENT_DEFAUT);
            return rep;
        }

        /// <summary>Controle les donnees saisies ; renvoie le message d'erreur ou null.</summary>
        private static string? Controler(clsParamNotif p)
        {
            foreach (clsModeleEmail m in p.MODELES)
            {
                DefModele? def = Defaut(m.ME_CODEMODELE);
                if (def == null) return "Modèle d'e-mail inconnu : " + m.ME_CODEMODELE + ".";
                string nom = def.Libelle.Split('(')[0].Trim();
                string sujet = (m.ME_SUJET ?? "").Trim(), corps = (m.ME_CORPS ?? "").Trim();
                if (sujet.Length == 0 || sujet.Length > 250) return "L'objet du modèle « " + nom + " » est obligatoire (250 caractères au plus).";
                if (corps.Length == 0 || corps.Length > 4000) return "Le texte du modèle « " + nom + " » est obligatoire (4000 caractères au plus).";
                if (m.ME_ACTIF != "O" && m.ME_ACTIF != "N") return "Valeur invalide pour l'activation du modèle « " + nom + " ».";
                foreach (Match t in Regex.Matches(sujet + "\n" + corps, @"\[[^\[\]\r\n]{1,80}\]"))
                {
                    if (!def.Variables.Any(v => string.Equals(v, t.Value, StringComparison.OrdinalIgnoreCase)))
                        return "Variable inconnue " + t.Value + " dans le modèle « " + nom + " ». Variables possibles : " + string.Join(", ", def.Variables) + ".";
                }
            }
            if (p.REL_ACTIF != "O" && p.REL_ACTIF != "N") return "Valeur invalide pour l'activation des relances.";
            if (!p.REL_DELAI.HasValue || p.REL_DELAI < 0 || p.REL_DELAI > 365) return "Les jours de grâce doivent être un nombre entier compris entre 0 et 365.";
            if (!p.REL_FREQUENCE.HasValue || p.REL_FREQUENCE < 1 || p.REL_FREQUENCE > 365) return "La fréquence des rappels doit être un nombre entier de jours compris entre 1 et 365.";
            if (!p.REL_HEURE.HasValue || p.REL_HEURE < 0 || p.REL_HEURE > 23) return "L'heure d'envoi des relances doit être comprise entre 0 et 23.";
            string delai = (p.DELAI_TRAITEMENT ?? "").Trim();
            if (delai.Length == 0 || delai.Length > 100) return "Le délai de traitement annoncé au client est obligatoire (100 caractères au plus), par exemple « 5 jours ouvrés ».";
            return null;
        }

        /// <summary>Ecran Parametres : lecture (enregistrer = false) ou enregistrement des modeles d'e-mails et des reglages de relance. Reserve aux ADMIN LOCAL / ADMIN RESEAU.</summary>
        public clsParamNotif Parametres(string appelant, bool enregistrer, clsParamNotif? saisie)
        {
            var rep = new clsParamNotif();
            clsDonnee d = NouvelleConnexion();
            try
            {
                d.pvgDemarrerTransaction();
                if (!EstAdministrateur(d, appelant))
                {
                    d.pvgTerminerTransaction(true);
                    rep.clsResultat = Resultat(false, "Accès refusé : réservé aux administrateurs.", "GNE0286");
                    return rep;
                }
                if (enregistrer && saisie != null)
                {
                    string? erreur = Controler(saisie);
                    if (erreur != null)
                    {
                        d.pvgTerminerTransaction(true);
                        rep.clsResultat = Resultat(false, erreur, "GNE0287");
                        return rep;
                    }
                    AssurerModeles(d);
                    foreach (clsModeleEmail m in saisie.MODELES)
                    {
                        Req(d, "UPDATE dbo.REQMODELEEMAIL SET ME_SUJET = @S, ME_CORPS = @B, ME_ACTIF = @A, ME_DATEMODIF = GETDATE() WHERE ME_CODEMODELE = @C",
                            ("@S", m.ME_SUJET.Trim()), ("@B", m.ME_CORPS.Trim()), ("@A", m.ME_ACTIF), ("@C", m.ME_CODEMODELE));
                    }
                    EcrireParametre(d, "RLACT", "RELANCES AUTOMATIQUES DES ETAPES EN RETARD ACTIVEES (O/N)", saisie.REL_ACTIF);
                    EcrireParametre(d, "RLDEL", "RELANCES AUTOMATIQUES : JOURS DE GRACE APRES LA DATE DE FIN DE L ETAPE", saisie.REL_DELAI!.Value.ToString());
                    EcrireParametre(d, "RLFRQ", "RELANCES AUTOMATIQUES : NOMBRE DE JOURS ENTRE DEUX RAPPELS POUR UNE MEME ETAPE", saisie.REL_FREQUENCE!.Value.ToString());
                    EcrireParametre(d, "RLHEU", "RELANCES AUTOMATIQUES : HEURE D ENVOI (0 A 23)", saisie.REL_HEURE!.Value.ToString());
                    EcrireParametre(d, "DLTRT", "DELAI DE TRAITEMENT ANNONCE AU CLIENT DANS LES E-MAILS", saisie.DELAI_TRAITEMENT.Trim());
                    Log.Info("Parametres des e-mails et des relances modifies par le compte " + appelant + ".");
                }
                rep = Lire(d);
                d.pvgTerminerTransaction(false);
                rep.clsResultat = Resultat(true, enregistrer ? "Paramètres enregistrés." : "");
                return rep;
            }
            catch (Exception ex)
            {
                try { d.pvgTerminerTransaction(true); } catch { }
                Log.Error("Erreur pendant la lecture/ecriture des parametres des e-mails : ", ex);
                bool tableAbsente = ex.Message.Contains("REQMODELEEMAIL", StringComparison.OrdinalIgnoreCase);
                rep.clsResultat = Resultat(false, tableAbsente
                    ? "Les e-mails paramétrables ne sont pas encore installés sur la base (script DEV-07_MAJ-03_notifications_email.sql)."
                    : "Une erreur est survenue. Veuillez réessayer plus tard.");
                return rep;
            }
        }
    }
}
