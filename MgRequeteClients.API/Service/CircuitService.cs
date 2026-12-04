using System.Data;
using System.Globalization;
using System.Reflection;
using log4net;
using MgRequeteClients.Tools.Classes;
using Microsoft.Data.SqlClient;

namespace MgRequeteClients.API.Service
{
    #region Modeles d'echange (DEV-02)

    /// <summary>Un role du circuit (ex. Directeur, Agent). « Observateur » : suit tout, n'agit jamais.</summary>
    public class clsCircuitRole
    {
        public string CR_CODE { get; set; } = "";
        public string CR_LIBELLE { get; set; } = "";
        public string CR_OBSERVATEUR { get; set; } = "N";
        public int CR_ORDRE { get; set; }
    }

    /// <summary>Une etape de REQREQUETEPARETAPE et le role qui l'execute dans le circuit ("" = etape hors circuit).</summary>
    public class clsCircuitEtape
    {
        public long RE_CODEETAPE { get; set; }
        public string RE_LIBELLEETAPE { get; set; } = "";
        public string CR_CODE { get; set; } = "";
    }

    /// <summary>Une transition : ce que peut faire un acteur sur une etape et ce qui se passe ensuite.</summary>
    public class clsCircuitTransition
    {
        public int CT_ID { get; set; }
        public int CT_ORDRE { get; set; }
        public long? CT_SOURCE { get; set; }
        public string CT_ACTION { get; set; } = "S";     // S soumettre / transmettre, V valider, R rejeter
        public string CT_ACTEUR { get; set; } = "E";     // E executant de l'etape, A attribuant de l'etape, R compte ayant CT_ROLEACTEUR (debut)
        public string CT_ROLEACTEUR { get; set; } = "";
        public string CT_LIBELLE { get; set; } = "";
        public long? CT_CIBLE { get; set; }
        public string CT_CLOTURE { get; set; } = "N";
        public string CT_DEST { get; set; } = "C";       // C choisi par l'acteur, A l'attribuant, P celui qui a execute CT_ETAPEREF
        public long? CT_ETAPEREF { get; set; }
        public string CT_ROLEDEST { get; set; } = "";
        public string CT_MOTIF { get; set; } = "N";
        public string CT_ACTIF { get; set; } = "O";
        public string CT_RECEVABLE { get; set; } = "N";  //04/12/2026 jijo : O = la requete doit avoir un avis RECEVABLE avant cette transition
    }

    /// <summary>Un compte operateur et ses roles dans le circuit.</summary>
    public class clsCircuitCompte
    {
        public string CU_CODECOMPTEUTULISATEUR { get; set; } = "";
        public string CU_NOMUTILISATEUR { get; set; } = "";
        public string AG_CODEAGENCE { get; set; } = "";
        public List<string> ROLES { get; set; } = new List<string>();
    }

    //04/12/2026 jijo debut
    /// <summary>Une agence du reseau (combo de l'administrateur reseau).</summary>
    public class clsCircuitAgence
    {
        public string AG_CODEAGENCE { get; set; } = "";
        public string AG_LIBELLE { get; set; } = "";
    }
    //04/12/2026 jijo fin

    /// <summary>Une action proposee a l'appelant sur une tache.</summary>
    public class clsCircuitAction
    {
        public int CT_ID { get; set; }
        public string CT_LIBELLE { get; set; } = "";
        public string CT_ACTION { get; set; } = "";
        public string CT_MOTIF { get; set; } = "N";
        public string CT_CLOTURE { get; set; } = "N";
        public bool CHOIX { get; set; }                       // l'acteur doit choisir le destinataire
        public string ROLEDEST { get; set; } = "";
        public string ROLEDEST_LIBELLE { get; set; } = "";
        public List<clsCircuitCompte> CANDIDATS { get; set; } = new List<clsCircuitCompte>();
        public string BLOQUE { get; set; } = "";             //04/12/2026 jijo : non vide = action visible mais impossible pour l'instant (raison affichee)
    }

    /// <summary>Une ligne d'etape de l'historique d'une requete.</summary>
    public class clsCircuitLigne
    {
        public string AT_INDEXETAPE { get; set; } = "";
        public long RE_CODEETAPE { get; set; }
        public string ETAPE { get; set; } = "";
        public string EXECUTANT { get; set; } = "";
        public string ATTRIBUEUR { get; set; } = "";
        public string STATUT { get; set; } = "";
        public string DATE_DEBUT { get; set; } = "";
        public string DATE_FIN { get; set; } = "";
        public string DATE_CLOTURE { get; set; } = "";
        public string DESCRIPTION { get; set; } = "";
        public string OBSERVATION { get; set; } = "";
        public List<string> DOCUMENTS { get; set; } = new List<string>(); //04/12/2026 jijo : noms des fichiers deposes a cette etape (lien = LIEN_FICHIERS + nom)
        public string CONSIGNE_MASQUEE { get; set; } = "N";  //04/12/2026 jijo : O = la consigne de cette etape est reservee (parametre « consignes visibles par tous » desactive)
    }

    //04/12/2026 jijo debut : DEV-08 - journal des actions et commentaires d'une requete
    /// <summary>Un evenement du journal d'une requete : commentaire libre ou action du circuit (transmission, validation, rejet, cloture...).</summary>
    public class clsCircuitEvenement
    {
        public string TYPE { get; set; } = "";               // C commentaire, S transmission, V validation, R rejet, K cloture, N non recevable, L resultat pris en compte
        public string LIBELLE { get; set; } = "";
        public string AUTEUR { get; set; } = "";
        public string DESTINATAIRE { get; set; } = "";
        public string ETAPE { get; set; } = "";
        public string DATE { get; set; } = "";               // jj/mm/aaaa hh:mm
        public string TEXTE { get; set; } = "";
        public string MASQUE { get; set; } = "N";            //04/12/2026 jijo : O = texte reserve a l'auteur, au destinataire et aux administrateurs / observateurs (consignes non visibles par tous)
    }
    //04/12/2026 jijo fin

    /// <summary>Une requete a suivre ou a traiter par l'appelant.</summary>
    public class clsCircuitTache
    {
        public string RQ_CODEREQUETE { get; set; } = "";
        public string CLIENT { get; set; } = "";
        public string TYPE_REQUETE { get; set; } = "";
        public string DATE_REQUETE { get; set; } = "";
        public string DESCRIPTION_REQUETE { get; set; } = "";
        public string A_AGIR { get; set; } = "N";             // O : l'appelant a au moins une action possible
        public string AT_INDEXETAPE { get; set; } = "";       // ligne d'etape concernee ("" = requete pas encore orientee)
        public long? RE_CODEETAPE { get; set; }
        public string ETAPE { get; set; } = "";
        public string STATUT { get; set; } = "";
        public string EXECUTANT { get; set; } = "";
        public string ATTRIBUEUR { get; set; } = "";
        public string DATE_DEBUT { get; set; } = "";
        public string DATE_FIN { get; set; } = "";
        public string DESCRIPTION { get; set; } = "";
        public string OBSERVATION { get; set; } = "";
        public string AVIS { get; set; } = "";                //04/12/2026 jijo : avis de recevabilite (« Recevable », « Non recevable » ou « En attente d'avis »)
        public string AVIS_POSSIBLE { get; set; } = "N";      //04/12/2026 jijo : O = l'appelant peut donner l'avis de recevabilite sur cette requete (ecrans Reclamations / Plaintes)
        public string AGENCE { get; set; } = "";              //04/12/2026 jijo : code de l'agence de la requete (agence du compte client)
        public string AGENCE_LIBELLE { get; set; } = "";      //04/12/2026 jijo
        public string CONSIGNE_MASQUEE { get; set; } = "N";   //04/12/2026 jijo : O = la consigne de l'etape en cours est reservee a ses acteurs
        public List<clsCircuitAction> ACTIONS { get; set; } = new List<clsCircuitAction>();
        public List<clsCircuitLigne> HISTORIQUE { get; set; } = new List<clsCircuitLigne>();
        public List<clsCircuitEvenement> JOURNAL { get; set; } = new List<clsCircuitEvenement>(); //04/12/2026 jijo : DEV-08
        public string PEUT_COMMENTER { get; set; } = "N";                                       //04/12/2026 jijo : DEV-08 - O = l'appelant peut ajouter un commentaire a cette requete
    }

    /// <summary>Enveloppe unique des appels du circuit (entree et sortie).</summary>
    public class clsCircuit
    {
        public string CU_APPELANT { get; set; } = "";
        // configuration
        public string CIRCUIT_ACTIF { get; set; } = "N";
        public bool? DETAIL { get; set; }                     // en entree de pvgCircuitCharger : true = renvoyer aussi la definition et les comptes (administrateurs)
        public List<clsCircuitRole>? ROLES { get; set; }
        public List<clsCircuitEtape>? ETAPES { get; set; }
        public List<clsCircuitTransition>? TRANSITIONS { get; set; }
        public List<clsCircuitCompte>? COMPTES { get; set; }
        public List<string> MES_ROLES { get; set; } = new List<string>();
        public bool EST_ADMIN { get; set; }
        public bool EST_OBSERVATEUR { get; set; }
        public bool PEUT_UTILISER { get; set; }               // actif ET (au moins un role ou administrateur) : affiche l'ecran « Circuit »
        // boite de travail
        public List<clsCircuitTache>? TACHES { get; set; }
        public List<clsCircuitCompte>? DESTINATAIRES { get; set; } //04/12/2026 jijo : DEV-08 - acteurs du circuit a qui adresser un commentaire (renvoye par pvgCircuitBoite)
        public string CLOTUREES { get; set; } = "";           //04/12/2026 jijo : en entree de pvgCircuitBoite, « O » = renvoyer les requetes CLOTUREES (consultation) au lieu des requetes en cours
        public string LIEN_FICHIERS { get; set; } = "";       //04/12/2026 jijo : debut du lien des fichiers deposes (meme parametre que l'ancien mode : ApiEndpoints:URL_ROOT_DOSSIER)
        //04/12/2026 jijo debut : agences et confidentialite des consignes
        public string AGENCE_FILTRE { get; set; } = "";       // en entree de pvgCircuitBoite : agence choisie (administrateur reseau) ; vide = toutes
        public bool EST_RESEAU { get; set; }                  // administrateur reseau : voit et agit dans toutes les agences (combo agence)
        public string MON_AGENCE { get; set; } = "";
        public List<clsCircuitAgence>? AGENCES { get; set; }  // renvoye aux administrateurs reseau seulement
        public string CONSIGNES_VISIBLES { get; set; } = ""; // « O » : tout le monde voit les consignes ; « N » : seuls les acteurs concernes (parametre CONSV)
        //04/12/2026 jijo fin
        // execution d'une action
        public string RQ_CODEREQUETE { get; set; } = "";
        public string AT_INDEXETAPE { get; set; } = "";
        public int CT_ID { get; set; }
        public string CU_DESTINATAIRE { get; set; } = "";
        public string COMMENTAIRE { get; set; } = "";
        public string DATE_FIN { get; set; } = "";
        public MgRequeteClients.DTO.BusinessObjects.clsResultat? clsResultat { get; set; }
    }

    #endregion

    /// <summary>
    /// DEV-02 : circuit de traitement des reclamations PARAMETRABLE.
    /// Le circuit (roles, role de chaque etape, transitions) est defini en base (tables REQCIRCUIT*), modifiable dans Parametres ;
    /// il n'est suivi que si le parametre CIRCT vaut « O ». Desactive (defaut), l'application fonctionne comme avant.
    /// Chaque ligne REQREQUETEETAPE garde « attribue par » (AT_ATTRIBUEUR) et son statut (AT_STATUT).
    /// </summary>
    public class CircuitService
    {
        private static readonly ILog Log = LogManager.GetLogger(MethodBase.GetCurrentMethod()!.DeclaringType);
        private static readonly DateTime VIDE = new DateTime(1900, 1, 2);
        private const int ID_RESULTAT_LU = -1; //04/12/2026 jijo : action speciale « J'ai pris connaissance du résultat » (pas une transition)

        private readonly IConfiguration _configuration;
        private static bool _verifie;
        private static readonly object _verrou = new object();

        public CircuitService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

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

        private static DateTime Dt(DataRow r, string col) => r[col] == DBNull.Value ? new DateTime(1900, 1, 1) : Convert.ToDateTime(r[col]);

        private static string Date(DateTime dt) => dt.Year <= 1900 ? "" : dt.ToString("dd/MM/yyyy");

        private static MgRequeteClients.DTO.BusinessObjects.clsResultat Resultat(bool ok, string message, string code = "")
        {
            return new MgRequeteClients.DTO.BusinessObjects.clsResultat
            {
                SL_RESULTAT = ok ? "TRUE" : "FALSE",
                SL_CODEMESSAGE = string.IsNullOrEmpty(code) ? (ok ? "SUCCESS" : "GNE0001") : code,
                SL_MESSAGE = message
            };
        }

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
                "VALUES (@C, '0001', @L, 0, 0, 0, 0, 0, 0, @V, 0, 'N'); SELECT 1",
                ("@C", code), ("@L", libelle), ("@V", valeur));
        }

        /// <summary>Le circuit est-il actif ? (parametre CIRCT = « O »). Jamais d'exception : en cas de doute, faux = fonctionnement habituel.</summary>
        public static bool EstActif(clsDonnee d)
        {
            try { return LireParametre(d, "CIRCT", "N").Equals("O", StringComparison.OrdinalIgnoreCase); }
            catch { return false; }
        }

        // ------------------------------------------------------------------ tables (meme definition que SQL/DEV-02_circuit.sql)

        private static void AssurerTables(clsDonnee d)
        {
            if (_verifie) return;
            lock (_verrou)
            {
                if (_verifie) return;
                Req(d,
                    "IF OBJECT_ID(N'dbo.REQCIRCUITROLE', N'U') IS NULL CREATE TABLE dbo.REQCIRCUITROLE (" +
                    "CR_CODE varchar(20) NOT NULL, CR_LIBELLE varchar(120) NOT NULL, CR_OBSERVATEUR char(1) NOT NULL CONSTRAINT DF_REQCIRCUITROLE_OBS DEFAULT ('N'), " +
                    "CR_ORDRE int NOT NULL CONSTRAINT DF_REQCIRCUITROLE_ORDRE DEFAULT (0), CONSTRAINT PK_REQCIRCUITROLE PRIMARY KEY (CR_CODE)); " +
                    "IF OBJECT_ID(N'dbo.REQCIRCUITROLECOMPTE', N'U') IS NULL BEGIN CREATE TABLE dbo.REQCIRCUITROLECOMPTE (" +
                    "CR_CODE varchar(20) NOT NULL, CU_CODECOMPTEUTULISATEUR decimal(35,0) NOT NULL, CONSTRAINT PK_REQCIRCUITROLECOMPTE PRIMARY KEY (CR_CODE, CU_CODECOMPTEUTULISATEUR)); " +
                    "CREATE INDEX IX_REQCIRCUITROLECOMPTE_COMPTE ON dbo.REQCIRCUITROLECOMPTE (CU_CODECOMPTEUTULISATEUR); END; " +
                    "IF OBJECT_ID(N'dbo.REQCIRCUITETAPE', N'U') IS NULL CREATE TABLE dbo.REQCIRCUITETAPE (" +
                    "RE_CODEETAPE bigint NOT NULL, CR_CODE varchar(20) NOT NULL, CONSTRAINT PK_REQCIRCUITETAPE PRIMARY KEY (RE_CODEETAPE)); " +
                    "IF OBJECT_ID(N'dbo.REQCIRCUITTRANSITION', N'U') IS NULL CREATE TABLE dbo.REQCIRCUITTRANSITION (" +
                    "CT_ID int IDENTITY(1,1) NOT NULL, CT_ORDRE int NOT NULL CONSTRAINT DF_REQCIRCUITTRANSITION_ORDRE DEFAULT (0), CT_SOURCE bigint NULL, " +
                    "CT_ACTION char(1) NOT NULL, CT_ACTEUR char(1) NOT NULL, CT_ROLEACTEUR varchar(20) NULL, CT_LIBELLE varchar(120) NOT NULL, CT_CIBLE bigint NULL, " +
                    "CT_CLOTURE char(1) NOT NULL CONSTRAINT DF_REQCIRCUITTRANSITION_CLOT DEFAULT ('N'), CT_DEST char(1) NOT NULL CONSTRAINT DF_REQCIRCUITTRANSITION_DEST DEFAULT ('C'), " +
                    "CT_ETAPEREF bigint NULL, CT_ROLEDEST varchar(20) NULL, CT_MOTIF char(1) NOT NULL CONSTRAINT DF_REQCIRCUITTRANSITION_MOTIF DEFAULT ('N'), " +
                    "CT_ACTIF char(1) NOT NULL CONSTRAINT DF_REQCIRCUITTRANSITION_ACTIF DEFAULT ('O'), CONSTRAINT PK_REQCIRCUITTRANSITION PRIMARY KEY (CT_ID)); " +
                    "IF COL_LENGTH('dbo.REQREQUETEETAPE', 'AT_ATTRIBUEUR') IS NULL ALTER TABLE dbo.REQREQUETEETAPE ADD AT_ATTRIBUEUR decimal(35,0) NULL; " +
                    "IF COL_LENGTH('dbo.REQREQUETEETAPE', 'AT_STATUT') IS NULL ALTER TABLE dbo.REQREQUETEETAPE ADD AT_STATUT varchar(10) NULL; " +
                    //04/12/2026 jijo debut : avis de recevabilite exige par une transition (colonne ajoutee ; l'etape « transmettre au Directeur » du schema d'origine l'exige) et resultats a communiquer au Charge
                    "IF COL_LENGTH('dbo.REQCIRCUITTRANSITION', 'CT_RECEVABLE') IS NULL BEGIN " +
                    "ALTER TABLE dbo.REQCIRCUITTRANSITION ADD CT_RECEVABLE char(1) NOT NULL CONSTRAINT DF_REQCIRCUITTRANSITION_RECEV DEFAULT ('N'); " +
                    "EXEC('UPDATE dbo.REQCIRCUITTRANSITION SET CT_RECEVABLE = ''O'' WHERE CT_SOURCE = 1 AND CT_ACTION = ''S'' AND CT_ACTEUR = ''E'' AND CT_CIBLE = 2'); END; " +
                    "IF OBJECT_ID(N'dbo.REQCIRCUITRESULTAT', N'U') IS NULL CREATE TABLE dbo.REQCIRCUITRESULTAT (" +
                    "RQ_CODEREQUETE decimal(35,0) NOT NULL, CU_CODECOMPTEUTULISATEUR decimal(35,0) NOT NULL, RR_DATE datetime NOT NULL CONSTRAINT DF_REQCIRCUITRESULTAT_DATE DEFAULT (GETDATE()), " +
                    "RR_LU char(1) NOT NULL CONSTRAINT DF_REQCIRCUITRESULTAT_LU DEFAULT ('N'), RR_DATELECTURE datetime NULL, CONSTRAINT PK_REQCIRCUITRESULTAT PRIMARY KEY (RQ_CODEREQUETE)); " +
                    //04/12/2026 jijo fin
                    //04/12/2026 jijo debut : DEV-08 - journal des actions et commentaires (meme definition que SQL/DEV-08_journal.sql)
                    "IF OBJECT_ID(N'dbo.REQCIRCUITJOURNAL', N'U') IS NULL BEGIN CREATE TABLE dbo.REQCIRCUITJOURNAL (" +
                    "CJ_ID bigint IDENTITY(1,1) NOT NULL, RQ_CODEREQUETE decimal(35,0) NOT NULL, AT_INDEXETAPE decimal(35,0) NULL, CJ_TYPE char(1) NOT NULL, CJ_LIBELLE varchar(120) NOT NULL, " +
                    "CU_AUTEUR decimal(35,0) NOT NULL, CU_DESTINATAIRE decimal(35,0) NULL, CJ_TEXTE varbinary(8000) NULL, CJ_DATE datetime NOT NULL CONSTRAINT DF_REQCIRCUITJOURNAL_DATE DEFAULT (GETDATE()), " +
                    "CONSTRAINT PK_REQCIRCUITJOURNAL PRIMARY KEY (CJ_ID)); CREATE INDEX IX_REQCIRCUITJOURNAL_REQUETE ON dbo.REQCIRCUITJOURNAL (RQ_CODEREQUETE); END; " +
                    "IF COL_LENGTH('dbo.REQCIRCUITJOURNAL', 'CJ_CONSIGNE') IS NULL ALTER TABLE dbo.REQCIRCUITJOURNAL ADD CJ_CONSIGNE char(1) NOT NULL CONSTRAINT DF_REQCIRCUITJOURNAL_CONSIGNE DEFAULT ('N'); " + // O = texte de type consigne (parametre CONSV)
                    //04/12/2026 jijo fin
                    "SELECT 1");
                if (Convert.ToInt32(Req(d, "SELECT COUNT(*) FROM dbo.REQCIRCUITROLE").Tables[0].Rows[0][0]) == 0)
                {
                    (string, string, string, int)[] roles =
                    {
                        ("CHARGE", "Chargé de réclamation", "N", 1),
                        ("RRC", "Responsable de la relation client en charge du traitement des réclamations", "N", 2),
                        ("DIRECTEUR", "Directeur", "N", 3),
                        ("AGENT", "Agent", "N", 4),
                        ("RISQUE", "Responsable Risque et Conformité", "N", 5),
                        ("OBSERVATEUR", "Directeur Commercial Marketing et Communication (acteur externe de contrôle)", "O", 6)
                    };
                    foreach (var r in roles)
                        Req(d, "INSERT INTO dbo.REQCIRCUITROLE (CR_CODE, CR_LIBELLE, CR_OBSERVATEUR, CR_ORDRE) VALUES (@C, @L, @O, @R); SELECT 1", ("@C", r.Item1), ("@L", r.Item2), ("@O", r.Item3), ("@R", r.Item4));
                }
                if (Convert.ToInt32(Req(d, "SELECT COUNT(*) FROM dbo.REQCIRCUITETAPE").Tables[0].Rows[0][0]) == 0)
                {
                    (long, string)[] etapes = { (1, "RRC"), (2, "DIRECTEUR"), (4, "AGENT"), (5, "RISQUE"), (6, "RRC") };
                    foreach (var e in etapes)
                        Req(d, "INSERT INTO dbo.REQCIRCUITETAPE (RE_CODEETAPE, CR_CODE) SELECT RE_CODEETAPE, @R FROM dbo.REQREQUETEPARETAPE WHERE RE_CODEETAPE = @E; SELECT 1", ("@E", e.Item1), ("@R", e.Item2));
                }
                if (Convert.ToInt32(Req(d, "SELECT COUNT(*) FROM dbo.REQCIRCUITTRANSITION").Tables[0].Rows[0][0]) == 0)
                {
                    // ordre, source, action, acteur, roleActeur, libelle, cible, cloture, dest, etapeRef, roleDest, motif
                    (int, long?, string, string, string?, string, long?, string, string, long?, string?, string)[] t =
                    {
                        (10, null, "S", "R", "CHARGE", "Transmettre au responsable de la relation client", 1, "N", "C", null, "RRC", "N"),
                        (20, 1, "S", "E", null, "Attribuer au Directeur concerné", 2, "N", "C", null, "DIRECTEUR", "N"),
                        (30, 2, "S", "E", null, "Confier à un agent", 4, "N", "C", null, "AGENT", "N"),
                        (40, 4, "S", "E", null, "Soumettre le résultat au Directeur", null, "N", "A", null, null, "N"),
                        (50, 4, "V", "A", null, "Valider et transmettre au Risque et Conformité", 5, "N", "C", null, "RISQUE", "N"),
                        (60, 4, "R", "A", null, "Rejeter et renvoyer à l'agent", 4, "N", "P", 4, null, "O"),
                        (70, 5, "V", "E", null, "Valider et transmettre au responsable de la relation client", 6, "N", "P", 1, null, "N"),
                        (80, 5, "R", "E", null, "Rejeter et renvoyer au Directeur", 2, "N", "P", 2, null, "O"),
                        (90, 6, "V", "E", null, "Valider et clôturer la requête", null, "O", "A", null, null, "N")
                    };
                    foreach (var x in t)
                        Req(d, "INSERT INTO dbo.REQCIRCUITTRANSITION (CT_ORDRE, CT_SOURCE, CT_ACTION, CT_ACTEUR, CT_ROLEACTEUR, CT_LIBELLE, CT_CIBLE, CT_CLOTURE, CT_DEST, CT_ETAPEREF, CT_ROLEDEST, CT_MOTIF) " +
                            "VALUES (@O, @S, @A, @E, @RA, @L, @C, @CL, @D, @ER, @RD, @M); SELECT 1",
                            ("@O", x.Item1), ("@S", x.Item2), ("@A", x.Item3), ("@E", x.Item4), ("@RA", x.Item5), ("@L", x.Item6), ("@C", x.Item7), ("@CL", x.Item8), ("@D", x.Item9), ("@ER", x.Item10), ("@RD", x.Item11), ("@M", x.Item12));
                    Req(d, "UPDATE dbo.REQCIRCUITTRANSITION SET CT_RECEVABLE = 'O' WHERE CT_ORDRE = 20 AND CT_SOURCE = 1 AND CT_CIBLE = 2; SELECT 1"); //04/12/2026 jijo : l'analyse transmise au Directeur exige un avis RECEVABLE
                }
                _verifie = true;
            }
        }

        // ------------------------------------------------------------------ lecture de la definition et des comptes

        private sealed class Definition
        {
            public List<clsCircuitRole> Roles = new();
            public List<clsCircuitEtape> Etapes = new();
            public List<clsCircuitTransition> Transitions = new();
        }

        private sealed class Compte
        {
            public decimal Code;
            public string Nom = "", Agence = "", Email = "", Na = "";
            public bool Actif;
            public bool Admin => Actif && (Na == "0002" || Na == "0003");
            public bool Reseau => Actif && Na == "0003"; //04/12/2026 jijo : administrateur reseau (toutes les agences)
        }

        private static long? Lng(DataRow r, string col) => r[col] == DBNull.Value ? null : Convert.ToInt64(r[col]);

        private static Definition LireDefinition(clsDonnee d)
        {
            var def = new Definition();
            foreach (DataRow r in Req(d, "SELECT CR_CODE, CR_LIBELLE, CR_OBSERVATEUR, CR_ORDRE FROM dbo.REQCIRCUITROLE ORDER BY CR_ORDRE, CR_CODE").Tables[0].Rows)
                def.Roles.Add(new clsCircuitRole { CR_CODE = Texte(r, "CR_CODE").Trim(), CR_LIBELLE = Texte(r, "CR_LIBELLE").Trim(), CR_OBSERVATEUR = Texte(r, "CR_OBSERVATEUR").Trim(), CR_ORDRE = Convert.ToInt32(r["CR_ORDRE"]) });
            foreach (DataRow r in Req(d,
                "SELECT P.RE_CODEETAPE, P.RE_LIBELLEETAPE, ISNULL(C.CR_CODE, '') AS CR_CODE FROM dbo.REQREQUETEPARETAPE P LEFT JOIN dbo.REQCIRCUITETAPE C ON C.RE_CODEETAPE = P.RE_CODEETAPE ORDER BY P.RE_CODEETAPE").Tables[0].Rows)
                def.Etapes.Add(new clsCircuitEtape { RE_CODEETAPE = Convert.ToInt64(r["RE_CODEETAPE"]), RE_LIBELLEETAPE = Texte(r, "RE_LIBELLEETAPE").Trim(), CR_CODE = Texte(r, "CR_CODE").Trim() });
            foreach (DataRow r in Req(d,
                "SELECT CT_ID, CT_ORDRE, CT_SOURCE, CT_ACTION, CT_ACTEUR, CT_ROLEACTEUR, CT_LIBELLE, CT_CIBLE, CT_CLOTURE, CT_DEST, CT_ETAPEREF, CT_ROLEDEST, CT_MOTIF, CT_ACTIF, CT_RECEVABLE FROM dbo.REQCIRCUITTRANSITION ORDER BY CT_ORDRE, CT_ID").Tables[0].Rows)
                def.Transitions.Add(new clsCircuitTransition
                {
                    CT_ID = Convert.ToInt32(r["CT_ID"]), CT_ORDRE = Convert.ToInt32(r["CT_ORDRE"]), CT_SOURCE = Lng(r, "CT_SOURCE"),
                    CT_ACTION = Texte(r, "CT_ACTION").Trim(), CT_ACTEUR = Texte(r, "CT_ACTEUR").Trim(), CT_ROLEACTEUR = Texte(r, "CT_ROLEACTEUR").Trim(),
                    CT_LIBELLE = Texte(r, "CT_LIBELLE").Trim(), CT_CIBLE = Lng(r, "CT_CIBLE"), CT_CLOTURE = Texte(r, "CT_CLOTURE").Trim(),
                    CT_DEST = Texte(r, "CT_DEST").Trim(), CT_ETAPEREF = Lng(r, "CT_ETAPEREF"), CT_ROLEDEST = Texte(r, "CT_ROLEDEST").Trim(),
                    CT_MOTIF = Texte(r, "CT_MOTIF").Trim(), CT_ACTIF = Texte(r, "CT_ACTIF").Trim(), CT_RECEVABLE = Texte(r, "CT_RECEVABLE").Trim() //04/12/2026 jijo
                });
            return def;
        }

        /// <summary>Comptes operateurs (TU 0001), actifs ou non, avec nom et e-mail dechiffres.</summary>
        private static Dictionary<decimal, Compte> LireComptes(clsDonnee d)
        {
            var res = new Dictionary<decimal, Compte>();
            DataSet ds = Req(d,
                "SELECT CU_CODECOMPTEUTULISATEUR, CU_NOMUTILISATEUR, AG_CODEAGENCE, CU_EMAIL, NA_CODETYPEUTILISATEUR, CU_ACTIF FROM dbo.FT_REQCOMPTEUTILISATEUR(@K) WHERE TU_CODETYPEUTILISATEUR = '0001'",
                ("@K", d.vogCleCryptage));
            foreach (DataRow r in ds.Tables[0].Rows)
            {
                if (!decimal.TryParse(Texte(r, "CU_CODECOMPTEUTULISATEUR").Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out decimal code)) continue;
                string nom = Texte(r, "CU_NOMUTILISATEUR").Trim();
                res[code] = new Compte
                {
                    Code = code, Nom = nom.Length > 0 ? nom : code.ToString(CultureInfo.InvariantCulture), Agence = Texte(r, "AG_CODEAGENCE").Trim(),
                    Email = Texte(r, "CU_EMAIL").Trim(), Na = Texte(r, "NA_CODETYPEUTILISATEUR").Trim(), Actif = Texte(r, "CU_ACTIF").Trim() == "O"
                };
            }
            return res;
        }

        private static Dictionary<decimal, HashSet<string>> LireRolesParCompte(clsDonnee d)
        {
            var res = new Dictionary<decimal, HashSet<string>>();
            foreach (DataRow r in Req(d, "SELECT CU_CODECOMPTEUTULISATEUR, CR_CODE FROM dbo.REQCIRCUITROLECOMPTE").Tables[0].Rows)
            {
                decimal cu = Convert.ToDecimal(r["CU_CODECOMPTEUTULISATEUR"]);
                if (!res.TryGetValue(cu, out HashSet<string>? s)) res[cu] = s = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                s.Add(Texte(r, "CR_CODE").Trim());
            }
            return res;
        }

        private static string Nom(Dictionary<decimal, Compte> comptes, decimal? cu) =>
            cu.HasValue && comptes.TryGetValue(cu.Value, out Compte? c) ? c.Nom : (cu.HasValue ? cu.Value.ToString(CultureInfo.InvariantCulture) : "");

        // ------------------------------------------------------------------ lignes d'etape

        private sealed class Ligne
        {
            public decimal Index;
            public int Agence;
            public decimal Requete;
            public decimal Executant;
            public long Etape;
            public string Description = "", Observation = "", Statut = "", Actif = "";
            public List<string> Docs = new List<string>(); //04/12/2026 jijo
            public decimal? Attribueur;
            public DateTime Debut, Fin, Cloture;
            public bool Ouverte => Cloture <= VIDE;
            public string StatutEffectif => string.IsNullOrEmpty(Statut) ? "EN_COURS" : Statut;
        }

        private static List<Ligne> LireLignes(clsDonnee d, string? requete, bool inclureCloturees = false) //04/12/2026 jijo (etait : sans inclureCloturees)
        {
            string sql =
                "SELECT E.AT_INDEXETAPE, E.AG_CODEAGENCE, E.RQ_CODEREQUETE, E.CU_CODECOMPTEUTULISATEURAGENTENCHARGE AS EXECUTANT, E.RE_CODEETAPE, " +
                "CAST(DECRYPTBYPASSPHRASE(@K, E.AT_DESCRIPTION) AS varchar(1000)) AS DESCR, CAST(DECRYPTBYPASSPHRASE(@K, E.AT_OBSERVATION) AS varchar(1000)) AS OBS, " +
                "E.AT_ATTRIBUEUR, E.AT_STATUT, E.AT_DATEDEBUTTRAITEMENTETAPE, E.AT_DATEFINTRAITEMENTETAPE, E.AT_DATECLOTUREETAPE, E.AT_ACTIF " +
                "FROM dbo.REQREQUETEETAPE E JOIN dbo.REQREQUETE R ON R.RQ_CODEREQUETE = E.RQ_CODEREQUETE " +
                "WHERE " + (inclureCloturees ? "1 = 1 " : "R.RQ_DATECLOTUREREQUETE <= '19000102' ") + (requete != null ? "AND E.RQ_CODEREQUETE = @R " : "") + "ORDER BY E.AT_INDEXETAPE"; //04/12/2026 jijo
            DataSet ds = requete != null ? Req(d, sql, ("@K", d.vogCleCryptage), ("@R", requete)) : Req(d, sql, ("@K", d.vogCleCryptage));
            var res = new List<Ligne>();
            foreach (DataRow r in ds.Tables[0].Rows)
                res.Add(new Ligne
                {
                    Index = Convert.ToDecimal(r["AT_INDEXETAPE"]), Agence = Convert.ToInt32(r["AG_CODEAGENCE"]), Requete = Convert.ToDecimal(r["RQ_CODEREQUETE"]),
                    Executant = Convert.ToDecimal(r["EXECUTANT"]), Etape = Convert.ToInt64(r["RE_CODEETAPE"]),
                    Description = Texte(r, "DESCR").Trim(), Observation = Texte(r, "OBS").Trim(), Statut = Texte(r, "AT_STATUT").Trim(), Actif = Texte(r, "AT_ACTIF").Trim(),
                    Attribueur = r["AT_ATTRIBUEUR"] == DBNull.Value ? null : Convert.ToDecimal(r["AT_ATTRIBUEUR"]),
                    Debut = Dt(r, "AT_DATEDEBUTTRAITEMENTETAPE"), Fin = Dt(r, "AT_DATEFINTRAITEMENTETAPE"), Cloture = Dt(r, "AT_DATECLOTUREETAPE")
                });
            //04/12/2026 jijo debut : fichiers deposes a chaque etape, cherches par AT_INDEXETAPE seul (cle primaire) : l'agence enregistree avec le fichier est celle de l'utilisateur qui l'a depose, pas celle de la requete
            if (res.Count > 0)
            {
                string sqlDocs =
                    "SELECT D.AT_INDEXETAPE, D.AT_NOMRAPPORT FROM dbo.REQREQUETEETAPEDOC D " +
                    "JOIN dbo.REQREQUETEETAPE E ON E.AT_INDEXETAPE = D.AT_INDEXETAPE JOIN dbo.REQREQUETE R ON R.RQ_CODEREQUETE = E.RQ_CODEREQUETE " +
                    "WHERE " + (inclureCloturees ? "1 = 1 " : "R.RQ_DATECLOTUREREQUETE <= '19000102' ") + (requete != null ? "AND E.RQ_CODEREQUETE = @R " : "") + "ORDER BY D.AT_INDEXETAPE, D.AT_CODEDOC";
                DataSet dsDocs = requete != null ? Req(d, sqlDocs, ("@R", requete)) : Req(d, sqlDocs);
                var parIndex = res.ToDictionary(x => x.Index);
                foreach (DataRow r in dsDocs.Tables[0].Rows)
                {
                    string nom = Texte(r, "AT_NOMRAPPORT").Trim();
                    if (nom.Length > 0 && parIndex.TryGetValue(Convert.ToDecimal(r["AT_INDEXETAPE"]), out Ligne? lg)) lg.Docs.Add(nom);
                }
            }
            //04/12/2026 jijo fin
            return res;
        }

        //04/12/2026 jijo debut : DEV-08 - journal des actions et commentaires
        private static void Journaliser(clsDonnee d, decimal requete, decimal? indexEtape, string type, string libelle, decimal auteur, decimal? destinataire, string? texte, bool consigne = false) //04/12/2026 jijo (consigne)
        {
            Req(d,
                "INSERT INTO dbo.REQCIRCUITJOURNAL (RQ_CODEREQUETE, AT_INDEXETAPE, CJ_TYPE, CJ_LIBELLE, CU_AUTEUR, CU_DESTINATAIRE, CJ_TEXTE, CJ_CONSIGNE) " + //04/12/2026 jijo
                "VALUES (@R, @I, @T, @L, @A, @D, CASE WHEN @X = '' THEN NULL ELSE ENCRYPTBYPASSPHRASE(@K, CAST(@X AS varchar(1000))) END, @CS); SELECT 1", //04/12/2026 jijo
                ("@R", requete), ("@I", indexEtape), ("@T", type), ("@L", libelle.Length > 120 ? libelle.Substring(0, 120) : libelle), ("@A", auteur), ("@D", destinataire),
                ("@X", texte ?? ""), ("@K", d.vogCleCryptage), ("@CS", consigne && !string.IsNullOrEmpty(texte) ? "O" : "N")); //04/12/2026 jijo
        }

        /// <summary>Journal de toutes les requetes (ou d'une seule), classe par requete, du plus ancien au plus recent.</summary>
        private static Dictionary<decimal, List<clsCircuitEvenement>> LireJournal(clsDonnee d, Definition def, Dictionary<decimal, Compte> comptes, List<Ligne> lignes, decimal? requete = null, decimal? me = null, bool voitConsignes = true) //04/12/2026 jijo (me, voitConsignes)
        {
            var res = new Dictionary<decimal, List<clsCircuitEvenement>>();
            DataSet ds = requete.HasValue
                ? Req(d, "SELECT RQ_CODEREQUETE, AT_INDEXETAPE, CJ_TYPE, CJ_LIBELLE, CU_AUTEUR, CU_DESTINATAIRE, CJ_DATE, CJ_CONSIGNE, CAST(DECRYPTBYPASSPHRASE(@K, CJ_TEXTE) AS varchar(1000)) AS TXT FROM dbo.REQCIRCUITJOURNAL WHERE RQ_CODEREQUETE = @R ORDER BY CJ_ID", ("@K", d.vogCleCryptage), ("@R", requete.Value)) //04/12/2026 jijo (CJ_CONSIGNE)
                : Req(d, "SELECT RQ_CODEREQUETE, AT_INDEXETAPE, CJ_TYPE, CJ_LIBELLE, CU_AUTEUR, CU_DESTINATAIRE, CJ_DATE, CJ_CONSIGNE, CAST(DECRYPTBYPASSPHRASE(@K, CJ_TEXTE) AS varchar(1000)) AS TXT FROM dbo.REQCIRCUITJOURNAL ORDER BY CJ_ID", ("@K", d.vogCleCryptage)); //04/12/2026 jijo (CJ_CONSIGNE)
            var etapeDeLigne = lignes.ToDictionary(x => x.Index, x => def.Etapes.FirstOrDefault(e => e.RE_CODEETAPE == x.Etape)?.RE_LIBELLEETAPE ?? x.Etape.ToString());
            foreach (DataRow r in ds.Tables[0].Rows)
            {
                decimal rq = Convert.ToDecimal(r["RQ_CODEREQUETE"]);
                if (!res.TryGetValue(rq, out List<clsCircuitEvenement>? l)) res[rq] = l = new List<clsCircuitEvenement>();
                decimal? idx = r["AT_INDEXETAPE"] == DBNull.Value ? null : Convert.ToDecimal(r["AT_INDEXETAPE"]);
                decimal? dest = r["CU_DESTINATAIRE"] == DBNull.Value ? null : Convert.ToDecimal(r["CU_DESTINATAIRE"]);
                //04/12/2026 jijo debut : consigne (texte adresse a quelqu'un) : reservee a son auteur et a son destinataire quand « consignes visibles par tous » est desactive (administrateurs / observateurs : voitConsignes)
                decimal auteur = Convert.ToDecimal(r["CU_AUTEUR"]);
                bool masque = !voitConsignes && Texte(r, "CJ_CONSIGNE").Trim() == "O" && !(me.HasValue && (auteur == me.Value || (dest.HasValue && dest.Value == me.Value)));
                //04/12/2026 jijo fin
                l.Add(new clsCircuitEvenement
                {
                    TYPE = Texte(r, "CJ_TYPE").Trim(), LIBELLE = Texte(r, "CJ_LIBELLE").Trim(), AUTEUR = Nom(comptes, Convert.ToDecimal(r["CU_AUTEUR"])), DESTINATAIRE = Nom(comptes, dest),
                    ETAPE = idx.HasValue && etapeDeLigne.TryGetValue(idx.Value, out string? et) ? et : "",
                    DATE = Convert.ToDateTime(r["CJ_DATE"]).ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture), TEXTE = masque ? "" : Texte(r, "TXT").Trim(), //04/12/2026 jijo (masque)
                    MASQUE = masque ? "O" : "N" //04/12/2026 jijo
                });
            }
            return res;
        }

        private static List<clsCircuitEvenement> JournalDe(Dictionary<decimal, List<clsCircuitEvenement>> journaux, decimal requete) =>
            journaux.TryGetValue(requete, out List<clsCircuitEvenement>? l) ? l : new List<clsCircuitEvenement>();

        /// <summary>Peut commenter : l'administrateur, toute personne intervenue sur la requete (executant ou attribueur), ou, avant l'orientation, tout titulaire d'un role ; jamais un simple observateur.</summary>
        private static bool PeutCommenter(List<Ligne> lignes, decimal me, bool admin, bool observateur, int nbRoles) =>
            admin || (!observateur && (lignes.Any(x => x.Executant == me || x.Attribueur == me) || (lignes.Count == 0 && nbRoles > 0)));
        //04/12/2026 jijo fin

        /// <summary>L'appelant peut-il declencher cette transition sur cette ligne (ou sur une requete sans ligne pour le debut) ?</summary>
        private static bool Permise(clsCircuitTransition t, Ligne? l, decimal me, HashSet<string> roles, bool admin)
        {
            if (t.CT_ACTIF != "O") return false;
            if (t.CT_SOURCE == null)
                return l == null && t.CT_ACTEUR == "R" && t.CT_ROLEACTEUR.Length > 0 && roles.Contains(t.CT_ROLEACTEUR);
            if (l == null || !l.Ouverte || l.Etape != t.CT_SOURCE) return false;
            if (t.CT_ACTEUR == "E") return l.StatutEffectif == "EN_COURS" && l.Executant == me;
            if (t.CT_ACTEUR == "A") return l.StatutEffectif == "SOUMISE" && (l.Attribueur == me || (l.Attribueur == null && admin));
            return false;
        }

        // ------------------------------------------------------------------ lecture / enregistrement de la configuration

        private static bool EstObservateur(Definition def, HashSet<string> roles) =>
            def.Roles.Any(r => r.CR_OBSERVATEUR == "O" && roles.Contains(r.CR_CODE));

        /// <summary>Etat du circuit pour l'appelant (menu) ; avec detail = true et appelant administrateur : definition complete et comptes.</summary>
        public clsCircuit Charger(string appelant, bool detail)
        {
            var rep = new clsCircuit();
            clsDonnee d = NouvelleConnexion();
            try
            {
                d.pvgDemarrerTransaction();
                AssurerTables(d);
                Definition def = LireDefinition(d);
                Dictionary<decimal, Compte> comptes = LireComptes(d);
                Dictionary<decimal, HashSet<string>> rolesComptes = LireRolesParCompte(d);
                decimal.TryParse(appelant, NumberStyles.None, CultureInfo.InvariantCulture, out decimal me);
                bool admin = comptes.TryGetValue(me, out Compte? moi) && moi.Admin;
                HashSet<string> mes = rolesComptes.TryGetValue(me, out HashSet<string>? s) ? s : new HashSet<string>();
                rep.CIRCUIT_ACTIF = EstActif(d) ? "O" : "N";
                rep.EST_ADMIN = admin;
                rep.MES_ROLES = mes.ToList();
                rep.EST_OBSERVATEUR = EstObservateur(def, mes);
                rep.PEUT_UTILISER = rep.CIRCUIT_ACTIF == "O" && (admin || mes.Count > 0);
                rep.CONSIGNES_VISIBLES = ConsignesVisiblesParTous(d) ? "O" : "N"; //04/12/2026 jijo
                if (detail && admin)
                {
                    rep.ROLES = def.Roles;
                    rep.ETAPES = def.Etapes;
                    rep.TRANSITIONS = def.Transitions;
                    rep.COMPTES = comptes.Values.Where(c => c.Actif).OrderBy(c => c.Nom).Select(c => new clsCircuitCompte
                    {
                        CU_CODECOMPTEUTULISATEUR = c.Code.ToString(CultureInfo.InvariantCulture), CU_NOMUTILISATEUR = c.Nom, AG_CODEAGENCE = c.Agence,
                        ROLES = rolesComptes.TryGetValue(c.Code, out HashSet<string>? rs) ? rs.ToList() : new List<string>()
                    }).ToList();
                }
                d.pvgTerminerTransaction(false);
                rep.clsResultat = Resultat(true, "");
                return rep;
            }
            catch (Exception ex)
            {
                try { d.pvgTerminerTransaction(true); } catch { }
                Log.Error("Circuit : lecture de la configuration en echec : ", ex);
                rep.clsResultat = Resultat(false, "Une erreur est survenue. Veuillez réessayer plus tard.");
                return rep;
            }
        }

        private static string? Controler(clsCircuit s)
        {
            if (s.CIRCUIT_ACTIF != "O" && s.CIRCUIT_ACTIF != "N") return "Valeur invalide pour l'activation du circuit.";
            if (s.ROLES == null || s.ETAPES == null || s.TRANSITIONS == null) return "La définition du circuit est incomplète.";
            var codesRoles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (clsCircuitRole r in s.ROLES)
            {
                r.CR_CODE = (r.CR_CODE ?? "").Trim().ToUpperInvariant();
                r.CR_LIBELLE = (r.CR_LIBELLE ?? "").Trim();
                if (!System.Text.RegularExpressions.Regex.IsMatch(r.CR_CODE, "^[A-Z0-9_]{1,20}$")) return "Le code d'un rôle ne peut contenir que des lettres, chiffres et _ (20 caractères au plus) : « " + r.CR_CODE + " ».";
                if (r.CR_LIBELLE.Length == 0 || r.CR_LIBELLE.Length > 120) return "Le libellé du rôle " + r.CR_CODE + " est obligatoire (120 caractères au plus).";
                if (r.CR_OBSERVATEUR != "O" && r.CR_OBSERVATEUR != "N") return "Valeur invalide pour « observateur » du rôle " + r.CR_CODE + ".";
                if (!codesRoles.Add(r.CR_CODE)) return "Le rôle " + r.CR_CODE + " est défini deux fois.";
            }
            var etapes = new HashSet<long>();
            foreach (clsCircuitEtape e in s.ETAPES)
            {
                e.CR_CODE = (e.CR_CODE ?? "").Trim().ToUpperInvariant();
                if (e.CR_CODE.Length == 0) continue; // etape hors circuit
                if (!codesRoles.Contains(e.CR_CODE)) return "L'étape " + e.RE_CODEETAPE + " est confiée à un rôle inconnu : " + e.CR_CODE + ".";
                if (s.ROLES.First(r => r.CR_CODE == e.CR_CODE).CR_OBSERVATEUR == "O") return "Un rôle « observateur » ne peut pas exécuter une étape (" + e.CR_CODE + ").";
                etapes.Add(e.RE_CODEETAPE);
            }
            foreach (clsCircuitTransition t in s.TRANSITIONS)
            {
                t.CT_LIBELLE = (t.CT_LIBELLE ?? "").Trim();
                t.CT_ROLEACTEUR = (t.CT_ROLEACTEUR ?? "").Trim().ToUpperInvariant();
                t.CT_ROLEDEST = (t.CT_ROLEDEST ?? "").Trim().ToUpperInvariant();
                string nom = t.CT_LIBELLE.Length > 0 ? "« " + t.CT_LIBELLE + " »" : "(sans libellé)";
                if (t.CT_LIBELLE.Length == 0 || t.CT_LIBELLE.Length > 120) return "Chaque transition a un libellé (120 caractères au plus).";
                if (t.CT_ACTION != "S" && t.CT_ACTION != "V" && t.CT_ACTION != "R") return "Action invalide pour la transition " + nom + ".";
                if (t.CT_ACTEUR != "E" && t.CT_ACTEUR != "A" && t.CT_ACTEUR != "R") return "Acteur invalide pour la transition " + nom + ".";
                if (t.CT_ACTIF != "O" && t.CT_ACTIF != "N") return "Valeur invalide pour l'activation de la transition " + nom + ".";
                if (t.CT_MOTIF != "O" && t.CT_MOTIF != "N") return "Valeur invalide pour « commentaire obligatoire » de la transition " + nom + ".";
                if (t.CT_CLOTURE != "O" && t.CT_CLOTURE != "N") return "Valeur invalide pour « clôture » de la transition " + nom + ".";
                if (string.IsNullOrEmpty(t.CT_RECEVABLE)) t.CT_RECEVABLE = "N"; //04/12/2026 jijo
                if (t.CT_RECEVABLE != "O" && t.CT_RECEVABLE != "N") return "Valeur invalide pour « avis recevable exigé » de la transition " + nom + "."; //04/12/2026 jijo
                if (t.CT_SOURCE == null)
                {
                    if (t.CT_ACTEUR != "R") return "La transition de départ " + nom + " doit être faite par un rôle (acteur « rôle »).";
                    if (!codesRoles.Contains(t.CT_ROLEACTEUR)) return "La transition de départ " + nom + " a un rôle acteur inconnu.";
                }
                else
                {
                    if (t.CT_ACTEUR == "R") return "L'acteur « rôle » est réservé à la transition de départ (" + nom + ").";
                    if (!etapes.Contains(t.CT_SOURCE.Value)) return "La transition " + nom + " part d'une étape qui n'est pas dans le circuit.";
                }
                if (t.CT_CLOTURE == "O" && t.CT_CIBLE != null) return "Une transition qui clôture la requête n'ouvre pas d'étape (" + nom + ").";
                if (t.CT_CIBLE != null)
                {
                    if (!etapes.Contains(t.CT_CIBLE.Value)) return "La transition " + nom + " ouvre une étape qui n'est pas dans le circuit.";
                    if (t.CT_DEST != "C" && t.CT_DEST != "A" && t.CT_DEST != "P") return "Destinataire invalide pour la transition " + nom + ".";
                    if (t.CT_DEST == "C" && !codesRoles.Contains(t.CT_ROLEDEST)) return "La transition " + nom + " demande de choisir un destinataire : indiquez son rôle.";
                    if (t.CT_DEST == "P" && (t.CT_ETAPEREF == null || !etapes.Contains(t.CT_ETAPEREF.Value))) return "La transition " + nom + " renvoie à celui qui a exécuté une étape : indiquez cette étape.";
                    if (t.CT_DEST == "A" && t.CT_SOURCE == null) return "Au départ, le destinataire doit être choisi (" + nom + ").";
                }
            }
            if (s.CIRCUIT_ACTIF == "O")
            {
                if (!s.TRANSITIONS.Any(t => t.CT_ACTIF == "O" && t.CT_SOURCE == null)) return "Pour activer le circuit, définissez au moins une transition de départ.";
                if (!s.TRANSITIONS.Any(t => t.CT_ACTIF == "O" && t.CT_CLOTURE == "O")) return "Pour activer le circuit, définissez au moins une transition qui clôture la requête.";
            }
            return null;
        }

        /// <summary>Enregistrement par un administrateur : activation, roles, role de chaque etape, transitions et (si fournis) roles des comptes.</summary>
        public clsCircuit Enregistrer(string appelant, clsCircuit saisie)
        {
            var rep = new clsCircuit();
            clsDonnee d = NouvelleConnexion();
            try
            {
                d.pvgDemarrerTransaction();
                AssurerTables(d);
                Dictionary<decimal, Compte> comptes = LireComptes(d);
                if (!decimal.TryParse(appelant, NumberStyles.None, CultureInfo.InvariantCulture, out decimal me) || !comptes.TryGetValue(me, out Compte? moi) || !moi.Admin)
                {
                    d.pvgTerminerTransaction(true);
                    rep.clsResultat = Resultat(false, "Accès refusé : réservé aux administrateurs.", "GNE0286");
                    return rep;
                }
                string? erreur = Controler(saisie);
                if (erreur != null)
                {
                    d.pvgTerminerTransaction(true);
                    rep.clsResultat = Resultat(false, erreur, "GNE0287");
                    return rep;
                }
                // etapes qui n'existent pas dans REQREQUETEPARETAPE
                var existantes = new HashSet<long>(Req(d, "SELECT RE_CODEETAPE FROM dbo.REQREQUETEPARETAPE").Tables[0].Rows.Cast<DataRow>().Select(r => Convert.ToInt64(r["RE_CODEETAPE"])));
                foreach (clsCircuitEtape e in saisie.ETAPES!)
                    if (e.CR_CODE.Length > 0 && !existantes.Contains(e.RE_CODEETAPE)) { d.pvgTerminerTransaction(true); rep.clsResultat = Resultat(false, "L'étape " + e.RE_CODEETAPE + " n'existe pas.", "GNE0287"); return rep; }

                Req(d, "DELETE FROM dbo.REQCIRCUITTRANSITION; DELETE FROM dbo.REQCIRCUITETAPE; DELETE FROM dbo.REQCIRCUITROLE; SELECT 1");
                foreach (clsCircuitRole r in saisie.ROLES!)
                    Req(d, "INSERT INTO dbo.REQCIRCUITROLE (CR_CODE, CR_LIBELLE, CR_OBSERVATEUR, CR_ORDRE) VALUES (@C, @L, @O, @R); SELECT 1", ("@C", r.CR_CODE), ("@L", r.CR_LIBELLE), ("@O", r.CR_OBSERVATEUR), ("@R", r.CR_ORDRE));
                foreach (clsCircuitEtape e in saisie.ETAPES!.Where(x => x.CR_CODE.Length > 0))
                    Req(d, "INSERT INTO dbo.REQCIRCUITETAPE (RE_CODEETAPE, CR_CODE) VALUES (@E, @R); SELECT 1", ("@E", e.RE_CODEETAPE), ("@R", e.CR_CODE));
                int ordre = 0;
                foreach (clsCircuitTransition t in saisie.TRANSITIONS!)
                {
                    ordre += 10;
                    Req(d, "INSERT INTO dbo.REQCIRCUITTRANSITION (CT_ORDRE, CT_SOURCE, CT_ACTION, CT_ACTEUR, CT_ROLEACTEUR, CT_LIBELLE, CT_CIBLE, CT_CLOTURE, CT_DEST, CT_ETAPEREF, CT_ROLEDEST, CT_MOTIF, CT_ACTIF, CT_RECEVABLE) " + //04/12/2026 jijo
                        "VALUES (@O, @S, @A, @E, @RA, @L, @C, @CL, @D, @ER, @RD, @M, @AC, @RV); SELECT 1", //04/12/2026 jijo
                        ("@O", ordre), ("@S", t.CT_SOURCE), ("@A", t.CT_ACTION), ("@E", t.CT_ACTEUR), ("@RA", t.CT_ROLEACTEUR.Length == 0 ? null : t.CT_ROLEACTEUR), ("@L", t.CT_LIBELLE),
                        ("@C", t.CT_CIBLE), ("@CL", t.CT_CLOTURE), ("@D", t.CT_CIBLE == null ? "A" : t.CT_DEST), ("@ER", t.CT_DEST == "P" ? t.CT_ETAPEREF : null),
                        ("@RD", t.CT_DEST == "C" && t.CT_CIBLE != null ? t.CT_ROLEDEST : null), ("@M", t.CT_MOTIF), ("@AC", t.CT_ACTIF), ("@RV", t.CT_SOURCE == null ? "N" : t.CT_RECEVABLE)); //04/12/2026 jijo
                }
                // affectations : on retire celles d'un role disparu, et on remplace celles des comptes fournis
                Req(d, "DELETE FROM dbo.REQCIRCUITROLECOMPTE WHERE CR_CODE NOT IN (SELECT CR_CODE FROM dbo.REQCIRCUITROLE); SELECT 1");
                if (saisie.COMPTES != null)
                {
                    var roles = new HashSet<string>(saisie.ROLES!.Select(r => r.CR_CODE));
                    Req(d, "DELETE FROM dbo.REQCIRCUITROLECOMPTE; SELECT 1");
                    foreach (clsCircuitCompte c in saisie.COMPTES)
                    {
                        if (!decimal.TryParse(c.CU_CODECOMPTEUTULISATEUR, NumberStyles.None, CultureInfo.InvariantCulture, out decimal cu) || !comptes.ContainsKey(cu)) continue;
                        foreach (string code in c.ROLES.Select(x => (x ?? "").Trim().ToUpperInvariant()).Distinct().Where(roles.Contains))
                            Req(d, "INSERT INTO dbo.REQCIRCUITROLECOMPTE (CR_CODE, CU_CODECOMPTEUTULISATEUR) VALUES (@R, @C); SELECT 1", ("@R", code), ("@C", cu));
                    }
                }
                EcrireParametre(d, "CIRCT", "CIRCUIT DE TRAITEMENT DES RECLAMATIONS ACTIVE (O/N) : O = SUIT LE CIRCUIT DEFINI, N = FONCTIONNEMENT HABITUEL", saisie.CIRCUIT_ACTIF);
                //04/12/2026 jijo debut : confidentialite des consignes (vide = inchange)
                if (saisie.CONSIGNES_VISIBLES == "O" || saisie.CONSIGNES_VISIBLES == "N")
                    EcrireParametre(d, "CONSV", "CONSIGNES VISIBLES PAR TOUS (O/N) : O = TOUT LE MONDE VOIT, N = SEULS LES ACTEURS CONCERNES", saisie.CONSIGNES_VISIBLES);
                //04/12/2026 jijo fin

                // avertissement : roles d'etape sans aucun compte
                Dictionary<decimal, HashSet<string>> rc = LireRolesParCompte(d);
                var sansCompte = saisie.ETAPES!.Where(e => e.CR_CODE.Length > 0).Select(e => e.CR_CODE).Distinct()
                    .Where(code => !rc.Any(kv => kv.Value.Contains(code) && comptes.TryGetValue(kv.Key, out Compte? c) && c.Actif)).ToList();
                Log.Info("Circuit de traitement modifie par le compte " + appelant + " (actif = " + saisie.CIRCUIT_ACTIF + ").");
                d.pvgTerminerTransaction(false);
                string message = "Circuit enregistré (" + (saisie.CIRCUIT_ACTIF == "O" ? "activé" : "désactivé") + ").";
                if (sansCompte.Count > 0) message += " Attention : aucun compte n'a encore le rôle " + string.Join(", ", sansCompte) + " ; les étapes concernées ne pourront pas être attribuées.";
                rep.clsResultat = Resultat(true, message);
                return rep;
            }
            catch (Exception ex)
            {
                try { d.pvgTerminerTransaction(true); } catch { }
                Log.Error("Circuit : enregistrement de la configuration en echec : ", ex);
                rep.clsResultat = Resultat(false, "Une erreur est survenue. Veuillez réessayer plus tard.");
                return rep;
            }
        }

        // ------------------------------------------------------------------ boite de travail

        private static clsCircuitLigne VersLigne(Ligne l, Definition def, Dictionary<decimal, Compte> comptes, bool masquerConsigne = false) => new clsCircuitLigne //04/12/2026 jijo (masquerConsigne)
        {
            AT_INDEXETAPE = l.Index.ToString(CultureInfo.InvariantCulture), RE_CODEETAPE = l.Etape,
            ETAPE = def.Etapes.FirstOrDefault(e => e.RE_CODEETAPE == l.Etape)?.RE_LIBELLEETAPE ?? l.Etape.ToString(),
            EXECUTANT = Nom(comptes, l.Executant), ATTRIBUEUR = Nom(comptes, l.Attribueur), STATUT = l.Ouverte && string.IsNullOrEmpty(l.Statut) ? "EN_COURS" : l.Statut,
            DATE_DEBUT = Date(l.Debut), DATE_FIN = Date(l.Fin), DATE_CLOTURE = Date(l.Cloture), DESCRIPTION = masquerConsigne ? "" : l.Description, OBSERVATION = l.Observation, //04/12/2026 jijo (masquerConsigne)
            CONSIGNE_MASQUEE = masquerConsigne && l.Description.Length > 0 ? "O" : "N", //04/12/2026 jijo
            DOCUMENTS = l.Docs //04/12/2026 jijo
        };

        //04/12/2026 jijo debut : perimetre par agence et confidentialite des consignes
        /// <summary>Agence de la requete = agence du compte client qui l'a deposee ("" si inconnue).</summary>
        private static string AgenceRequete(clsDonnee d, decimal requete)
        {
            DataSet ds = Req(d, "SELECT TOP 1 C.AG_CODEAGENCE FROM dbo.REQREQUETE R JOIN dbo.REQCOMPTEUTILISATEUR C ON C.CU_CODECOMPTEUTULISATEUR = R.CU_CODECOMPTEUTULISATEUR WHERE R.RQ_CODEREQUETE = @R", ("@R", requete));
            return ds.Tables[0].Rows.Count == 0 ? "" : Texte(ds.Tables[0].Rows[0], "AG_CODEAGENCE").Trim();
        }

        /// <summary>
        /// L'appelant a-t-il cette requete dans son perimetre ? Administrateur reseau et observateurs : toutes les agences ; les autres : les requetes de leur agence,
        /// plus celles ou ils sont intervenus (executant ou attribueur : une requete confiee a quelqu'un d'une autre agence ne doit pas disparaitre de sa boite).
        /// </summary>
        private static bool DansPerimetre(Compte moi, bool observateur, string agenceRequete, List<Ligne>? lignes, decimal me) =>
            moi.Reseau || observateur || agenceRequete == moi.Agence || (lignes != null && lignes.Any(x => x.Executant == me || x.Attribueur == me));

        private static bool ConsignesVisiblesParTous(clsDonnee d) => !LireParametre(d, "CONSV", "O").Equals("N", StringComparison.OrdinalIgnoreCase);
        //04/12/2026 jijo fin

        /// <summary>04/12/2026 jijo : premiere etape du circuit = celle ouverte par la transition de depart ; c'est elle qui donne l'avis de recevabilite.</summary>
        private static long? PremiereEtape(Definition def) =>
            def.Transitions.Where(x => x.CT_ACTIF == "O" && x.CT_SOURCE == null && x.CT_CIBLE != null).OrderBy(x => x.CT_ORDRE).Select(x => x.CT_CIBLE).FirstOrDefault();

        private static string LibelleAvis(string rs) => rs == "01" ? "Recevable" : rs == "02" ? "Non recevable" : "En attente d'avis"; //04/12/2026 jijo

        private static List<clsCircuitAction> ActionsPour(Definition def, Ligne? l, decimal me, HashSet<string> roles, bool admin,
            Dictionary<decimal, Compte> comptes, Dictionary<decimal, HashSet<string>> rolesComptes, string rs = "") //04/12/2026 jijo (rs : avis de recevabilite de la requete)
        {
            var res = new List<clsCircuitAction>();
            foreach (clsCircuitTransition t in def.Transitions.Where(x => Permise(x, l, me, roles, admin)))
            {
                var a = new clsCircuitAction
                {
                    CT_ID = t.CT_ID, CT_LIBELLE = t.CT_LIBELLE, CT_ACTION = t.CT_ACTION, CT_MOTIF = t.CT_MOTIF, CT_CLOTURE = t.CT_CLOTURE,
                    CHOIX = t.CT_CIBLE != null && t.CT_DEST == "C", ROLEDEST = t.CT_ROLEDEST,
                    BLOQUE = t.CT_RECEVABLE == "O" && rs != "01" ? "Donnez d'abord un avis RECEVABLE sur cette requête (bouton « Avis recevabilité » de l'écran Réclamations)." : "" //04/12/2026 jijo
                };
                if (a.CHOIX)
                {
                    a.ROLEDEST_LIBELLE = def.Roles.FirstOrDefault(r => r.CR_CODE == t.CT_ROLEDEST)?.CR_LIBELLE ?? t.CT_ROLEDEST;
                    a.CANDIDATS = comptes.Values.Where(c => c.Actif && rolesComptes.TryGetValue(c.Code, out HashSet<string>? rs) && rs.Contains(t.CT_ROLEDEST))
                        .OrderBy(c => c.Nom).Select(c => new clsCircuitCompte { CU_CODECOMPTEUTULISATEUR = c.Code.ToString(CultureInfo.InvariantCulture), CU_NOMUTILISATEUR = c.Nom, AG_CODEAGENCE = c.Agence }).ToList();
                }
                res.Add(a);
            }
            return res;
        }

        /// <summary>Requetes en cours : ce que l'appelant peut faire (a agir en premier) et ce qu'il suit. Les administrateurs et observateurs voient tout.</summary>
        public clsCircuit Boite(string appelant, bool cloturees = false, string agenceFiltre = "") //04/12/2026 jijo (etait : Boite(string appelant))
        {
            var rep = new clsCircuit();
            clsDonnee d = NouvelleConnexion();
            try
            {
                d.pvgDemarrerTransaction();
                AssurerTables(d);
                rep.CIRCUIT_ACTIF = EstActif(d) ? "O" : "N";
                rep.LIEN_FICHIERS = _configuration.GetSection("ApiEndpoints:URL_ROOT_DOSSIER").Value ?? string.Empty; //04/12/2026 jijo
                Definition def = LireDefinition(d);
                Dictionary<decimal, Compte> comptes = LireComptes(d);
                Dictionary<decimal, HashSet<string>> rolesComptes = LireRolesParCompte(d);
                if (!decimal.TryParse(appelant, NumberStyles.None, CultureInfo.InvariantCulture, out decimal me) || !comptes.TryGetValue(me, out Compte? moi) || !moi.Actif)
                {
                    d.pvgTerminerTransaction(true);
                    rep.clsResultat = Resultat(false, "Accès refusé.", "GNE0286");
                    return rep;
                }
                HashSet<string> mes = rolesComptes.TryGetValue(me, out HashSet<string>? s) ? s : new HashSet<string>();
                bool admin = moi.Admin, voitTout = admin || EstObservateur(def, mes);
                rep.EST_ADMIN = admin;
                rep.MES_ROLES = mes.ToList();
                rep.EST_OBSERVATEUR = EstObservateur(def, mes);
                rep.PEUT_UTILISER = rep.CIRCUIT_ACTIF == "O" && (admin || mes.Count > 0);
                //04/12/2026 jijo debut : perimetre par agence (administrateur reseau et observateurs : toutes ; filtre d'agence = administrateur reseau) et confidentialite des consignes
                bool observateur = EstObservateur(def, mes);
                bool voitConsignes = ConsignesVisiblesParTous(d) || admin || observateur;
                rep.CONSIGNES_VISIBLES = ConsignesVisiblesParTous(d) ? "O" : "N";
                rep.EST_RESEAU = moi.Reseau;
                rep.MON_AGENCE = moi.Agence;
                var libellesAgences = new Dictionary<string, string>();
                foreach (DataRow ra in Req(d, "SELECT AG_CODEAGENCE, AG_RAISONSOCIAL FROM dbo.AGENCE ORDER BY AG_CODEAGENCE").Tables[0].Rows)
                    libellesAgences[Texte(ra, "AG_CODEAGENCE").Trim()] = Texte(ra, "AG_RAISONSOCIAL").Trim();
                if (moi.Reseau) rep.AGENCES = libellesAgences.Select(kv => new clsCircuitAgence { AG_CODEAGENCE = kv.Key, AG_LIBELLE = kv.Value }).ToList();
                string filtreAgence = moi.Reseau ? (agenceFiltre ?? "").Trim() : "";
                Func<Ligne, clsCircuitLigne> versLigne = l => VersLigne(l, def, comptes, !voitConsignes && l.Executant != me && l.Attribueur != me);
                //04/12/2026 jijo fin

                //04/12/2026 jijo debut : consultation des requetes CLOTUREES (historique et fichiers deposes) : tout pour les administrateurs / observateurs, sinon celles ou l'appelant est intervenu (executant ou attribueur)
                if (cloturees)
                {
                    var clot = new List<clsCircuitTache>();
                    if (rep.PEUT_UTILISER)
                    {
                        List<Ligne> toutesLignes = LireLignes(d, null, true); //04/12/2026 jijo (DEV-08 : lignes aussi utiles au journal)
                        var parReq = toutesLignes.GroupBy(l => l.Requete).ToDictionary(g => g.Key, g => g.ToList());
                        var journauxClot = LireJournal(d, def, comptes, toutesLignes, null, me, voitConsignes); //04/12/2026 jijo : DEV-08 (me, voitConsignes)
                        DataSet rc = Req(d,
                            "SELECT TOP 300 R.RQ_CODEREQUETE, R.RQ_DATESAISIEREQUETE, R.RQ_DATECLOTUREREQUETE, ISNULL(R.RS_CODESTATUTRECEVABILITE, '') AS RS, ISNULL(R.RQ_OBSERVATIONCLOTUREDEFINITIVE, '') AS CLOT, ISNULL(T.TR_LIBELLETYEREQUETE, '') AS TYPE_REQ, " +
                            "ISNULL((SELECT TOP 1 CA.AG_CODEAGENCE FROM dbo.REQCOMPTEUTILISATEUR CA WHERE CA.CU_CODECOMPTEUTULISATEUR = R.CU_CODECOMPTEUTULISATEUR), '') AS AGENCE, " + //04/12/2026 jijo
                            "ISNULL(CAST(DECRYPTBYPASSPHRASE(@K, R.RQ_DESCRIPTIONREQUETE) AS varchar(1000)), CAST(R.RQ_DESCRIPTIONREQUETE AS varchar(1000))) AS DESCR, " +
                            "ISNULL((SELECT TOP 1 C.CU_NOMUTILISATEUR FROM dbo.FT_REQCOMPTEUTILISATEUR(@K) C WHERE CONVERT(decimal(35,0), C.CU_CODECOMPTEUTULISATEUR) = R.CU_CODECOMPTEUTULISATEUR), '') AS CLIENT " +
                            "FROM dbo.REQREQUETE R LEFT JOIN dbo.REQTYPEREQUETE T ON T.TR_CODETYEREQUETE = R.TR_CODETYEREQUETE " +
                            "WHERE R.RQ_DATECLOTUREREQUETE > '19000102' AND EXISTS (SELECT 1 FROM dbo.REQREQUETEETAPE E WHERE E.RQ_CODEREQUETE = R.RQ_CODEREQUETE) ORDER BY R.RQ_DATECLOTUREREQUETE DESC, R.RQ_CODEREQUETE DESC", ("@K", d.vogCleCryptage));
                        foreach (DataRow r in rc.Tables[0].Rows)
                        {
                            decimal code = Convert.ToDecimal(r["RQ_CODEREQUETE"]);
                            if (!parReq.TryGetValue(code, out List<Ligne>? ls)) continue;
                            if (!voitTout && !ls.Any(x => x.Executant == me || x.Attribueur == me)) continue;
                            string agenceClot = Texte(r, "AGENCE").Trim(); //04/12/2026 jijo debut
                            if (!DansPerimetre(moi, observateur, agenceClot, ls, me)) continue;
                            if (filtreAgence.Length > 0 && agenceClot != filtreAgence) continue;
                            //04/12/2026 jijo fin
                            string description = Texte(r, "DESCR").Trim();
                            clot.Add(new clsCircuitTache
                            {
                                AGENCE = agenceClot, AGENCE_LIBELLE = libellesAgences.TryGetValue(agenceClot, out string? libAgClot) ? libAgClot : "", //04/12/2026 jijo
                                RQ_CODEREQUETE = code.ToString(CultureInfo.InvariantCulture), CLIENT = Texte(r, "CLIENT").Trim(), TYPE_REQUETE = Texte(r, "TYPE_REQ").Trim(),
                                DATE_REQUETE = Date(Dt(r, "RQ_DATESAISIEREQUETE")), DESCRIPTION_REQUETE = description.Length > 400 ? description.Substring(0, 400) + "…" : description,
                                JOURNAL = JournalDe(journauxClot, code), //04/12/2026 jijo : DEV-08
                                AVIS = LibelleAvis(Texte(r, "RS").Trim()), ETAPE = "Requête clôturée", STATUT = "CLOTUREE", A_AGIR = "N", DATE_FIN = Date(Dt(r, "RQ_DATECLOTUREREQUETE")),
                                DESCRIPTION = Texte(r, "CLOT").Trim(), OBSERVATION = ls.OrderByDescending(x => x.Index).Select(x => x.Observation).FirstOrDefault(x => x.Length > 0) ?? "",
                                HISTORIQUE = ls.Select(versLigne).ToList() //04/12/2026 jijo (etait : VersLigne(x, def, comptes))
                            });
                        }
                    }
                    rep.TACHES = clot;
                    d.pvgTerminerTransaction(false);
                    rep.clsResultat = Resultat(true, "");
                    return rep;
                }
                //04/12/2026 jijo fin

                List<Ligne> lignes = LireLignes(d, null);
                var parRequete = lignes.GroupBy(l => l.Requete).ToDictionary(g => g.Key, g => g.ToList());
                var journaux = LireJournal(d, def, comptes, lignes, null, me, voitConsignes); //04/12/2026 jijo : DEV-08 (me, voitConsignes)
                bool observateurSeul = EstObservateur(def, mes) && !admin; //04/12/2026 jijo : DEV-08
                rep.DESTINATAIRES = comptes.Values.Where(c => c.Actif && c.Code != me && (c.Admin || (rolesComptes.TryGetValue(c.Code, out HashSet<string>? rc2) && rc2.Count > 0)))
                    .OrderBy(c => c.Nom).Select(c => new clsCircuitCompte { CU_CODECOMPTEUTULISATEUR = c.Code.ToString(CultureInfo.InvariantCulture), CU_NOMUTILISATEUR = c.Nom, AG_CODEAGENCE = c.Agence,
                        ROLES = rolesComptes.TryGetValue(c.Code, out HashSet<string>? rc3) ? rc3.ToList() : new List<string>() }).ToList(); //04/12/2026 jijo : DEV-08

                DataSet req = Req(d,
                    "SELECT TOP 500 R.RQ_CODEREQUETE, R.RQ_DATESAISIEREQUETE, ISNULL(R.RS_CODESTATUTRECEVABILITE, '') AS RS, ISNULL(T.TR_LIBELLETYEREQUETE, '') AS TYPE_REQ, " + //04/12/2026 jijo (RS)
                    "ISNULL((SELECT TOP 1 CA.AG_CODEAGENCE FROM dbo.REQCOMPTEUTILISATEUR CA WHERE CA.CU_CODECOMPTEUTULISATEUR = R.CU_CODECOMPTEUTULISATEUR), '') AS AGENCE, " + //04/12/2026 jijo
                    "ISNULL(CAST(DECRYPTBYPASSPHRASE(@K, R.RQ_DESCRIPTIONREQUETE) AS varchar(1000)), CAST(R.RQ_DESCRIPTIONREQUETE AS varchar(1000))) AS DESCR, " +
                    "ISNULL((SELECT TOP 1 C.CU_NOMUTILISATEUR FROM dbo.FT_REQCOMPTEUTILISATEUR(@K) C WHERE CONVERT(decimal(35,0), C.CU_CODECOMPTEUTULISATEUR) = R.CU_CODECOMPTEUTULISATEUR), '') AS CLIENT " +
                    "FROM dbo.REQREQUETE R LEFT JOIN dbo.REQTYPEREQUETE T ON T.TR_CODETYEREQUETE = R.TR_CODETYEREQUETE " +
                    "WHERE R.RQ_DATECLOTUREREQUETE <= '19000102' ORDER BY R.RQ_CODEREQUETE DESC", ("@K", d.vogCleCryptage));
                var taches = new List<clsCircuitTache>();
                foreach (DataRow r in req.Tables[0].Rows)
                {
                    decimal code = Convert.ToDecimal(r["RQ_CODEREQUETE"]);
                    parRequete.TryGetValue(code, out List<Ligne>? ls);
                    ls ??= new List<Ligne>();
                    string description = Texte(r, "DESCR").Trim();
                    string rs = Texte(r, "RS").Trim(); //04/12/2026 jijo
                    //04/12/2026 jijo debut : perimetre par agence
                    string agenceReq = Texte(r, "AGENCE").Trim();
                    if (!DansPerimetre(moi, observateur, agenceReq, ls, me)) continue;
                    if (filtreAgence.Length > 0 && agenceReq != filtreAgence) continue;
                    //04/12/2026 jijo fin
                    var baseTache = new Func<clsCircuitTache>(() => new clsCircuitTache
                    {
                        AGENCE = agenceReq, AGENCE_LIBELLE = libellesAgences.TryGetValue(agenceReq, out string? libAg) ? libAg : "", //04/12/2026 jijo
                        AVIS = LibelleAvis(rs), //04/12/2026 jijo
                        JOURNAL = JournalDe(journaux, code), PEUT_COMMENTER = PeutCommenter(ls, me, admin, observateurSeul, mes.Count) ? "O" : "N", //04/12/2026 jijo : DEV-08
                        RQ_CODEREQUETE = code.ToString(CultureInfo.InvariantCulture), CLIENT = Texte(r, "CLIENT").Trim(), TYPE_REQUETE = Texte(r, "TYPE_REQ").Trim(),
                        DATE_REQUETE = Date(Dt(r, "RQ_DATESAISIEREQUETE")), DESCRIPTION_REQUETE = description.Length > 400 ? description.Substring(0, 400) + "…" : description,
                        HISTORIQUE = ls.Select(versLigne).ToList() //04/12/2026 jijo (etait : VersLigne(x, def, comptes))
                    });
                    List<Ligne> ouvertes = ls.Where(x => x.Ouverte).ToList();
                    if (ls.Count == 0)
                    {
                        List<clsCircuitAction> acts = ActionsPour(def, null, me, mes, admin, comptes, rolesComptes, rs); //04/12/2026 jijo (rs)
                        if (acts.Count == 0 && !voitTout) continue;
                        clsCircuitTache t = baseTache();
                        t.ETAPE = rs == "02" ? "Non recevable : complément attendu" : "Pas encore orientée"; t.STATUT = rs == "02" ? "A_COMPLETER" : "A_ORIENTER"; t.ACTIONS = acts; t.A_AGIR = acts.Count > 0 ? "O" : "N"; //04/12/2026 jijo (non recevable)
                        taches.Add(t);
                        continue;
                    }
                    if (ouvertes.Count == 0)
                    {
                        //04/12/2026 jijo debut : requete jugee non recevable en mode circuit : retour au Charge, qui apporte un complement et la renvoie au responsable
                        if (rs == "02")
                        {
                            List<clsCircuitAction> actsNr = ActionsPour(def, null, me, mes, admin, comptes, rolesComptes, rs);
                            if (actsNr.Count == 0 && !voitTout) continue;
                            clsCircuitTache tnr = baseTache();
                            Ligne? derniere = ls.OrderByDescending(x => x.Index).First();
                            tnr.ETAPE = "Non recevable : complément attendu"; tnr.STATUT = "A_COMPLETER"; tnr.ACTIONS = actsNr; tnr.A_AGIR = actsNr.Count > 0 ? "O" : "N";
                            tnr.DESCRIPTION = derniere.Observation; tnr.EXECUTANT = Nom(comptes, derniere.Executant);
                            taches.Add(tnr);
                            continue;
                        }
                        //04/12/2026 jijo fin
                        if (!voitTout) continue;
                        clsCircuitTache t = baseTache();
                        t.ETAPE = "Aucune étape ouverte"; t.STATUT = "SANS_ETAPE";
                        taches.Add(t);
                        continue;
                    }
                    foreach (Ligne l in ouvertes)
                    {
                        List<clsCircuitAction> acts = ActionsPour(def, l, me, mes, admin, comptes, rolesComptes, rs); //04/12/2026 jijo (rs)
                        bool concerne = l.Executant == me || l.Attribueur == me;
                        if (acts.Count == 0 && !voitTout && !concerne) continue;
                        clsCircuitTache t = baseTache();
                        t.AVIS_POSSIBLE = l.Etape == PremiereEtape(def) && l.Executant == me && l.StatutEffectif == "EN_COURS" ? "O" : "N"; //04/12/2026 jijo
                        clsCircuitLigne v = versLigne(l); //04/12/2026 jijo (etait : VersLigne(l, def, comptes))
                        t.CONSIGNE_MASQUEE = v.CONSIGNE_MASQUEE; //04/12/2026 jijo
                        t.AT_INDEXETAPE = v.AT_INDEXETAPE; t.RE_CODEETAPE = l.Etape; t.ETAPE = v.ETAPE; t.STATUT = v.STATUT; t.EXECUTANT = v.EXECUTANT; t.ATTRIBUEUR = v.ATTRIBUEUR;
                        t.DATE_DEBUT = v.DATE_DEBUT; t.DATE_FIN = v.DATE_FIN; t.DESCRIPTION = v.DESCRIPTION; t.OBSERVATION = v.OBSERVATION;
                        t.ACTIONS = acts; t.A_AGIR = acts.Count > 0 ? "O" : "N";
                        taches.Add(t);
                    }
                }
                //04/12/2026 jijo debut : « Recevoir le resultat » : requetes cloturees dont le resultat reste a communiquer a l'appelant (le Charge qui les avait enregistrees)
                DataSet resu = Req(d,
                    "SELECT S.RQ_CODEREQUETE, R.RQ_DATESAISIEREQUETE, R.RQ_DATECLOTUREREQUETE, ISNULL(R.RS_CODESTATUTRECEVABILITE, '') AS RS, ISNULL(R.RQ_OBSERVATIONCLOTUREDEFINITIVE, '') AS CLOT, ISNULL(T.TR_LIBELLETYEREQUETE, '') AS TYPE_REQ, " +
                    "ISNULL(CAST(DECRYPTBYPASSPHRASE(@K, R.RQ_DESCRIPTIONREQUETE) AS varchar(1000)), CAST(R.RQ_DESCRIPTIONREQUETE AS varchar(1000))) AS DESCR, " +
                    "ISNULL((SELECT TOP 1 C.CU_NOMUTILISATEUR FROM dbo.FT_REQCOMPTEUTILISATEUR(@K) C WHERE CONVERT(decimal(35,0), C.CU_CODECOMPTEUTULISATEUR) = R.CU_CODECOMPTEUTULISATEUR), '') AS CLIENT " +
                    "FROM dbo.REQCIRCUITRESULTAT S JOIN dbo.REQREQUETE R ON R.RQ_CODEREQUETE = S.RQ_CODEREQUETE LEFT JOIN dbo.REQTYPEREQUETE T ON T.TR_CODETYEREQUETE = R.TR_CODETYEREQUETE " +
                    "WHERE S.RR_LU = 'N' AND S.CU_CODECOMPTEUTULISATEUR = @ME ORDER BY S.RQ_CODEREQUETE DESC", ("@K", d.vogCleCryptage), ("@ME", me));
                foreach (DataRow r in resu.Tables[0].Rows)
                {
                    decimal code = Convert.ToDecimal(r["RQ_CODEREQUETE"]);
                    List<Ligne> ls = LireLignes(d, code.ToString(CultureInfo.InvariantCulture), true);
                    string description = Texte(r, "DESCR").Trim();
                    clsCircuitTache tr = new clsCircuitTache
                    {
                        RQ_CODEREQUETE = code.ToString(CultureInfo.InvariantCulture), CLIENT = Texte(r, "CLIENT").Trim(), TYPE_REQUETE = Texte(r, "TYPE_REQ").Trim(),
                        DATE_REQUETE = Date(Dt(r, "RQ_DATESAISIEREQUETE")), DESCRIPTION_REQUETE = description.Length > 400 ? description.Substring(0, 400) + "…" : description,
                        JOURNAL = JournalDe(journaux, code), //04/12/2026 jijo : DEV-08
                        AVIS = LibelleAvis(Texte(r, "RS").Trim()), ETAPE = "Résultat à prendre en compte", STATUT = "RESULTAT", A_AGIR = "O", DATE_FIN = Date(Dt(r, "RQ_DATECLOTUREREQUETE")),
                        DESCRIPTION = Texte(r, "CLOT").Trim(), OBSERVATION = ls.OrderByDescending(x => x.Index).Select(x => x.Observation).FirstOrDefault(x => x.Length > 0) ?? "",
                        HISTORIQUE = ls.Select(versLigne).ToList() //04/12/2026 jijo (etait : VersLigne(x, def, comptes))
                    };
                    tr.ACTIONS.Add(new clsCircuitAction { CT_ID = ID_RESULTAT_LU, CT_LIBELLE = "J'ai pris connaissance du résultat", CT_ACTION = "V", CT_MOTIF = "N" });
                    taches.Add(tr);
                }
                //04/12/2026 jijo fin
                rep.TACHES = taches.OrderByDescending(t => t.A_AGIR).ThenByDescending(t => decimal.Parse(t.RQ_CODEREQUETE, CultureInfo.InvariantCulture)).ToList();
                d.pvgTerminerTransaction(false);
                rep.clsResultat = Resultat(true, "");
                return rep;
            }
            catch (Exception ex)
            {
                try { d.pvgTerminerTransaction(true); } catch { }
                Log.Error("Circuit : lecture de la boite de travail en echec : ", ex);
                rep.clsResultat = Resultat(false, "Une erreur est survenue. Veuillez réessayer plus tard.");
                return rep;
            }
        }

        // ------------------------------------------------------------------ execution d'une action

        private static DateTime? AnalyserDate(string? texte)
        {
            if (string.IsNullOrWhiteSpace(texte)) return null;
            string[] formats = { "dd/MM/yyyy", "dd-MM-yyyy", "yyyy-MM-dd", "yyyy/MM/dd" };
            return DateTime.TryParseExact(texte.Trim(), formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dt) ? dt.Date : null;
        }

        private static clsCircuit Refus(clsDonnee d, clsCircuit rep, string message, string code = "GNE0287")
        {
            try { d.pvgTerminerTransaction(true); } catch { }
            rep.clsResultat = Resultat(false, message, code);
            return rep;
        }

        //04/12/2026 jijo debut
        // ------------------------------------------------------------------ ecrans habituels (Reclamations, Plaintes, Suivi) quand le circuit est actif

        /// <summary>
        /// Controle d'une mise a jour de requete (pvgMajReqrequete, TYPEOPERATION 1) quand le circuit est actif : la cloture n'est plus possible par ce chemin,
        /// et l'avis de recevabilite n'est donne que par le responsable a qui la requete a ete transmise pour analyse. Renvoie le message de refus, ou null.
        /// </summary>
        public static string? ControlerMajRequete(clsDonnee d, string appelant, string? typeOperation, string? codeRequete, string? rsNouveau, string? dateCloture)
        {
            if (typeOperation != "1") return null;
            try
            {
                if (!EstActif(d)) return null;
                DateTime? cloture = AnalyserDate(dateCloture);
                if (cloture.HasValue && cloture.Value > VIDE) return "Le circuit de traitement est activé : la clôture de la requête se fait depuis l'écran « Circuit ».";
                if (!decimal.TryParse((codeRequete ?? "").Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out decimal cr)) return null;
                DataSet rq = Req(d, "SELECT ISNULL(RS_CODESTATUTRECEVABILITE, '') FROM dbo.REQREQUETE WHERE RQ_CODEREQUETE = @R", ("@R", cr));
                if (rq.Tables[0].Rows.Count == 0) return null;
                if ((rsNouveau ?? "").Trim() == Convert.ToString(rq.Tables[0].Rows[0][0])!.Trim()) return null; // pas de changement d'avis : simple enregistrement
                Definition def = LireDefinition(d);
                long? premiere = PremiereEtape(def);
                decimal.TryParse((appelant ?? "").Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out decimal me);
                bool autorise = premiere != null && LireLignes(d, cr.ToString(CultureInfo.InvariantCulture))
                    .Any(x => x.Ouverte && x.Etape == premiere && x.Executant == me && x.StatutEffectif == "EN_COURS");
                return autorise ? null : "Le circuit de traitement est activé : l'avis de recevabilité est donné par le responsable à qui la requête a été transmise pour analyse.";
            }
            catch (Exception ex)
            {
                Log.Error("Circuit : controle de l'avis de recevabilite en echec : ", ex);
                return "Une erreur est survenue. Veuillez réessayer plus tard.";
            }
        }

        /// <summary>
        /// Apres un avis de recevabilite enregistre : si l'avis est « NON RECEVABLE » (circuit actif), l'etape d'analyse de l'appelant est refermee (rejetee)
        /// et la requete revient au Charge (ecran Circuit + e-mail) pour qu'il apporte un complement. Sans effet dans les autres cas.
        /// </summary>
        public void ApresAvis(string appelant, string? codeRequete, string? motif)
        {
            clsDonnee d = NouvelleConnexion();
            var emails = new List<EmailPret>();
            try
            {
                d.pvgDemarrerTransaction();
                AssurerTables(d); //04/12/2026 jijo : DEV-08 (le journal doit exister)
                if (!EstActif(d) || !decimal.TryParse((codeRequete ?? "").Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out decimal cr)) { d.pvgTerminerTransaction(false); return; }
                DataSet rq = Req(d, "SELECT ISNULL(RS_CODESTATUTRECEVABILITE, '') FROM dbo.REQREQUETE WHERE RQ_CODEREQUETE = @R", ("@R", cr));
                if (rq.Tables[0].Rows.Count == 0 || Convert.ToString(rq.Tables[0].Rows[0][0])!.Trim() != "02") { d.pvgTerminerTransaction(false); return; }
                Definition def = LireDefinition(d);
                long? premiere = PremiereEtape(def);
                decimal.TryParse((appelant ?? "").Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out decimal me);
                Ligne? l = LireLignes(d, cr.ToString(CultureInfo.InvariantCulture)).FirstOrDefault(x => x.Ouverte && x.Etape == premiere && x.Executant == me && x.StatutEffectif == "EN_COURS");
                if (l == null) { d.pvgTerminerTransaction(false); return; }
                string texte = string.IsNullOrWhiteSpace(motif) ? "Requête jugée non recevable." : motif.Trim();
                if (texte.Length > 900) texte = texte.Substring(0, 900);
                Req(d,
                    "UPDATE dbo.REQREQUETEETAPE SET AT_STATUT = 'REJETEE', AT_DATECLOTUREETAPE = @D, AT_OBSERVATION = ENCRYPTBYPASSPHRASE(@K, CAST(@O AS varchar(1000))) WHERE AT_INDEXETAPE = @I; SELECT 1",
                    ("@D", DateTime.Today), ("@K", d.vogCleCryptage), ("@O", texte), ("@I", l.Index));
                Dictionary<decimal, Compte> comptes = LireComptes(d);
                Journaliser(d, cr, l.Index, "N", "Avis : non recevable", me, l.Attribueur, texte); //04/12/2026 jijo : DEV-08
                if (l.Attribueur.HasValue && comptes.TryGetValue(l.Attribueur.Value, out Compte? charge))
                {
                    try
                    {
                        EmailPret? e = new NotificationsEmailService(_configuration).PreparerEmailCircuit(d, l.Index.ToString(CultureInfo.InvariantCulture), charge.Email, texte, NotificationsEmailService.CIRCUITNR);
                        if (e != null) emails.Add(e);
                    }
                    catch (Exception ex) { Log.Error("Circuit : e-mail de non-recevabilite non prepare : ", ex); }
                }
                Log.Info("Circuit : requete " + cr + " jugee non recevable par le compte " + appelant + " ; retour au charge.");
                d.pvgTerminerTransaction(false);
                try { new NotificationsEmailService(_configuration).Expedier(emails); } catch (Exception ex) { Log.Error("Circuit : envoi des e-mails en echec : ", ex); }
            }
            catch (Exception ex)
            {
                try { d.pvgTerminerTransaction(true); } catch { }
                Log.Error("Circuit : traitement de la non-recevabilite en echec : ", ex);
            }
        }
        //04/12/2026 jijo fin

        //04/12/2026 jijo debut : DEV-08 - commentaire libre sur une requete en cours (sans changer d'etape), trace dans le journal, e-mail au destinataire eventuel
        public clsCircuit Commenter(string appelant, clsCircuit dem)
        {
            var rep = new clsCircuit();
            clsDonnee d = NouvelleConnexion();
            var emails = new List<EmailPret>();
            try
            {
                d.pvgDemarrerTransaction();
                AssurerTables(d);
                if (!EstActif(d)) return Refus(d, rep, "Le circuit de traitement n'est pas activé.");
                Dictionary<decimal, Compte> comptes = LireComptes(d);
                if (!decimal.TryParse(appelant, NumberStyles.None, CultureInfo.InvariantCulture, out decimal me) || !comptes.TryGetValue(me, out Compte? moi) || !moi.Actif)
                    return Refus(d, rep, "Accès refusé.", "GNE0286");
                Definition def = LireDefinition(d);
                Dictionary<decimal, HashSet<string>> rolesComptes = LireRolesParCompte(d);
                HashSet<string> mes = rolesComptes.TryGetValue(me, out HashSet<string>? s) ? s : new HashSet<string>();
                if (!decimal.TryParse(dem.RQ_CODEREQUETE, NumberStyles.None, CultureInfo.InvariantCulture, out decimal codeRequete)) return Refus(d, rep, "Requête inconnue.");
                DataSet rq = Req(d, "SELECT RQ_DATECLOTUREREQUETE FROM dbo.REQREQUETE WHERE RQ_CODEREQUETE = @R", ("@R", codeRequete));
                if (rq.Tables[0].Rows.Count == 0) return Refus(d, rep, "Requête inconnue.");
                if (Dt(rq.Tables[0].Rows[0], "RQ_DATECLOTUREREQUETE") > VIDE) return Refus(d, rep, "Cette requête est clôturée : on ne peut plus la commenter.");
                string texte = (dem.COMMENTAIRE ?? "").Trim();
                if (texte.Length == 0) return Refus(d, rep, "Saisissez un commentaire.");
                if (texte.Length > 900) return Refus(d, rep, "Le commentaire ne peut pas dépasser 900 caractères.");
                List<Ligne> lignes = LireLignes(d, codeRequete.ToString(CultureInfo.InvariantCulture), true);
                if (!PeutCommenter(lignes, me, moi.Admin, EstObservateur(def, mes), mes.Count)) return Refus(d, rep, "Vous ne pouvez pas commenter cette requête.", "GNE0286");
                if (!DansPerimetre(moi, EstObservateur(def, mes), AgenceRequete(d, codeRequete), lignes, me)) return Refus(d, rep, "Cette requête relève d'une autre agence : vous ne pouvez pas la commenter.", "GNE0286"); //04/12/2026 jijo

                decimal? idx = null;
                if (decimal.TryParse(dem.AT_INDEXETAPE, NumberStyles.None, CultureInfo.InvariantCulture, out decimal demandee) && lignes.Any(x => x.Index == demandee)) idx = demandee;
                else idx = lignes.Where(x => x.Ouverte).OrderByDescending(x => x.Index).Select(x => (decimal?)x.Index).FirstOrDefault() ?? lignes.OrderByDescending(x => x.Index).Select(x => (decimal?)x.Index).FirstOrDefault();

                decimal? destinataire = null;
                if (!string.IsNullOrWhiteSpace(dem.CU_DESTINATAIRE))
                {
                    if (!decimal.TryParse(dem.CU_DESTINATAIRE.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out decimal choisi) || !comptes.TryGetValue(choisi, out Compte? cd) || !cd.Actif
                        || !(cd.Admin || (rolesComptes.TryGetValue(choisi, out HashSet<string>? rd) && rd.Count > 0)))
                        return Refus(d, rep, "Le destinataire choisi n'est pas un acteur du circuit.");
                    destinataire = choisi;
                }

                Journaliser(d, codeRequete, idx, "C", "Commentaire", me, destinataire, texte, destinataire.HasValue); //04/12/2026 jijo (consigne : commentaire adresse a quelqu'un)
                if (destinataire.HasValue && destinataire.Value != me)
                {
                    try
                    {
                        EmailPret? e = new NotificationsEmailService(_configuration).PreparerEmailCommentaire(d, codeRequete.ToString(CultureInfo.InvariantCulture), idx?.ToString(CultureInfo.InvariantCulture), comptes[destinataire.Value].Email, moi.Nom + " : " + texte);
                        if (e != null) emails.Add(e);
                    }
                    catch (Exception ex) { Log.Error("Circuit : e-mail du commentaire non prepare : ", ex); }
                }
                Log.Info("Circuit : compte " + appelant + " - commentaire sur la requete " + codeRequete + ".");
                d.pvgTerminerTransaction(false);
                try { new NotificationsEmailService(_configuration).Expedier(emails); } catch (Exception ex) { Log.Error("Circuit : envoi des e-mails en echec : ", ex); }
                rep.clsResultat = Resultat(true, "Commentaire enregistré.");
                return rep;
            }
            catch (Exception ex)
            {
                try { d.pvgTerminerTransaction(true); } catch { }
                Log.Error("Circuit : commentaire en echec : ", ex);
                rep.clsResultat = Resultat(false, "Une erreur est survenue. Veuillez réessayer plus tard.");
                return rep;
            }
        }
        //04/12/2026 jijo fin

        //04/12/2026 jijo debut : rapport de l'executant SANS fichier (en circuit actif, l'ancien « Valider » est refuse et le depot de fichier exigeait une piece jointe ; en mode classique le fichier est facultatif)
        /// <summary>Enregistre l'observation de l'executant sur sa ligne d'etape ouverte (RQ_CODEREQUETE, AT_INDEXETAPE, COMMENTAIRE). N'ajoute aucun fichier, ne change ni l'etape ni le statut.</summary>
        public clsCircuit Rapport(string appelant, clsCircuit dem)
        {
            var rep = new clsCircuit();
            clsDonnee d = NouvelleConnexion();
            try
            {
                d.pvgDemarrerTransaction();
                if (!EstActif(d)) return Refus(d, rep, "Le circuit de traitement n'est pas activé.");
                Dictionary<decimal, Compte> comptes = LireComptes(d);
                if (!decimal.TryParse(appelant, NumberStyles.None, CultureInfo.InvariantCulture, out decimal me) || !comptes.TryGetValue(me, out Compte? moi) || !moi.Actif)
                    return Refus(d, rep, "Accès refusé.", "GNE0286");
                if (!decimal.TryParse(dem.RQ_CODEREQUETE, NumberStyles.None, CultureInfo.InvariantCulture, out decimal codeRequete)) return Refus(d, rep, "Requête inconnue.");
                if (!decimal.TryParse(dem.AT_INDEXETAPE, NumberStyles.None, CultureInfo.InvariantCulture, out decimal indexEtape)) return Refus(d, rep, "Étape inconnue.");
                string texte = (dem.COMMENTAIRE ?? "").Trim();
                if (texte.Length > 900) return Refus(d, rep, "Le rapport ne peut pas dépasser 900 caractères.");
                Ligne? l = LireLignes(d, codeRequete.ToString(CultureInfo.InvariantCulture)).FirstOrDefault(x => x.Index == indexEtape && x.Ouverte);
                if (l == null || l.Executant != me || l.StatutEffectif != "EN_COURS")
                    return Refus(d, rep, "Vous ne pouvez enregistrer un rapport que sur une étape en cours qui vous est confiée.", "GNE0286");
                if (texte.Length > 0)
                    Req(d, "UPDATE dbo.REQREQUETEETAPE SET AT_OBSERVATION = ENCRYPTBYPASSPHRASE(@K, CAST(@O AS varchar(1000))) WHERE AT_INDEXETAPE = @I; SELECT 1",
                        ("@K", d.vogCleCryptage), ("@O", texte), ("@I", l.Index));
                Log.Info("Circuit : compte " + appelant + " - rapport (sans fichier) sur la requete " + codeRequete + ", etape " + indexEtape + ".");
                d.pvgTerminerTransaction(false);
                rep.clsResultat = Resultat(true, "Rapport enregistré.");
                return rep;
            }
            catch (Exception ex)
            {
                try { d.pvgTerminerTransaction(true); } catch { }
                Log.Error("Circuit : rapport en echec : ", ex);
                rep.clsResultat = Resultat(false, "Une erreur est survenue. Veuillez réessayer plus tard.");
                return rep;
            }
        }
        //04/12/2026 jijo fin

        /// <summary>Execute une transition du circuit : controle de l'acteur, fermeture de la ligne, ouverture de la suivante, cloture eventuelle, e-mails.</summary>
        public clsCircuit Executer(string appelant, clsCircuit dem)
        {
            var rep = new clsCircuit();
            clsDonnee d = NouvelleConnexion();
            var notifications = new NotificationsEmailService(_configuration);
            var emails = new List<EmailPret>();
            try
            {
                d.pvgDemarrerTransaction();
                AssurerTables(d);
                if (!EstActif(d)) return Refus(d, rep, "Le circuit de traitement n'est pas activé.");
                Dictionary<decimal, Compte> comptes = LireComptes(d);
                if (!decimal.TryParse(appelant, NumberStyles.None, CultureInfo.InvariantCulture, out decimal me) || !comptes.TryGetValue(me, out Compte? moi) || !moi.Actif)
                    return Refus(d, rep, "Accès refusé.", "GNE0286");
                Definition def = LireDefinition(d);
                Dictionary<decimal, HashSet<string>> rolesComptes = LireRolesParCompte(d);
                HashSet<string> mes = rolesComptes.TryGetValue(me, out HashSet<string>? s) ? s : new HashSet<string>();

                if (!decimal.TryParse(dem.RQ_CODEREQUETE, NumberStyles.None, CultureInfo.InvariantCulture, out decimal codeRequete)) return Refus(d, rep, "Requête inconnue.");
                //04/12/2026 jijo debut : « J'ai pris connaissance du resultat » (le Charge accuse reception du resultat d'une requete cloturee)
                if (dem.CT_ID == ID_RESULTAT_LU)
                {
                    DataSet lu = Req(d, "UPDATE dbo.REQCIRCUITRESULTAT SET RR_LU = 'O', RR_DATELECTURE = GETDATE() WHERE RQ_CODEREQUETE = @R AND CU_CODECOMPTEUTULISATEUR = @C AND RR_LU = 'N'; SELECT @@ROWCOUNT", ("@R", codeRequete), ("@C", me));
                    if (Convert.ToInt32(lu.Tables[0].Rows[0][0]) == 0) return Refus(d, rep, "Aucun résultat à prendre en compte pour cette requête.");
                    Journaliser(d, codeRequete, null, "L", "Résultat pris en compte", me, null, null); //04/12/2026 jijo : DEV-08
                    d.pvgTerminerTransaction(false);
                    rep.clsResultat = Resultat(true, "Résultat pris en compte.");
                    return rep;
                }
                //04/12/2026 jijo fin
                DataSet rq = Req(d, "SELECT RQ_DATECLOTUREREQUETE, RQ_DATEFINTRAITEMENTREQUETE, CU_CODECOMPTEUTULISATEUR, ISNULL(RS_CODESTATUTRECEVABILITE, '') AS RS FROM dbo.REQREQUETE WHERE RQ_CODEREQUETE = @R", ("@R", codeRequete)); //04/12/2026 jijo (RS)
                if (rq.Tables[0].Rows.Count == 0) return Refus(d, rep, "Requête inconnue.");
                DataRow rr = rq.Tables[0].Rows[0];
                string rsActuel = Texte(rr, "RS").Trim(); //04/12/2026 jijo
                if (Dt(rr, "RQ_DATECLOTUREREQUETE") > VIDE) return Refus(d, rep, "Cette requête est déjà clôturée.");

                clsCircuitTransition? t = def.Transitions.FirstOrDefault(x => x.CT_ID == dem.CT_ID);
                if (t == null || t.CT_ACTIF != "O") return Refus(d, rep, "Action inconnue ou désactivée.");
                List<Ligne> lignes = LireLignes(d, codeRequete.ToString(CultureInfo.InvariantCulture));
                //04/12/2026 jijo : on n'agit que dans son agence (administrateur reseau : toutes) ou sur une requete ou l'on est deja intervenu
                if (!DansPerimetre(moi, EstObservateur(def, mes), AgenceRequete(d, codeRequete), lignes, me)) return Refus(d, rep, "Cette requête relève d'une autre agence : vous ne pouvez pas agir dessus.", "GNE0286");
                Ligne? l = null;
                if (t.CT_SOURCE != null)
                {
                    decimal.TryParse(dem.AT_INDEXETAPE, NumberStyles.None, CultureInfo.InvariantCulture, out decimal idx);
                    l = lignes.FirstOrDefault(x => x.Index == idx);
                }
                else if (lignes.Any(x => x.Ouverte) || (lignes.Count > 0 && rsActuel != "02")) return Refus(d, rep, "Cette requête est déjà orientée."); //04/12/2026 jijo (etait : lignes.Count > 0) : une requete non recevable peut etre renvoyee apres complement
                if (!Permise(t, l, me, mes, moi.Admin)) return Refus(d, rep, "Vous ne pouvez pas faire cette action sur cette requête (rôle, étape ou état de l'étape).", "GNE0286");

                string commentaire = (dem.COMMENTAIRE ?? "").Trim();
                if (commentaire.Length > 900) return Refus(d, rep, "Le commentaire ne peut pas dépasser 900 caractères.");
                if (t.CT_MOTIF == "O" && commentaire.Length == 0) return Refus(d, rep, "Un commentaire (motif) est obligatoire pour « " + t.CT_LIBELLE + " ».");
                //04/12/2026 jijo debut
                if (t.CT_RECEVABLE == "O" && rsActuel != "01") return Refus(d, rep, "Donnez d'abord un avis RECEVABLE sur cette requête (bouton « Avis recevabilité » de l'écran Réclamations).");
                bool renvoiApresNonRecevable = t.CT_SOURCE == null && rsActuel == "02";
                if (renvoiApresNonRecevable && commentaire.Length == 0) return Refus(d, rep, "Précisez le complément apporté à la requête (commentaire obligatoire).");
                //04/12/2026 jijo fin

                DateTime auj = DateTime.Today;
                decimal? destinataire = null;
                if (t.CT_CIBLE != null)
                {
                    switch (t.CT_DEST)
                    {
                        case "C":
                            if (!decimal.TryParse(dem.CU_DESTINATAIRE, NumberStyles.None, CultureInfo.InvariantCulture, out decimal choisi)) return Refus(d, rep, "Choisissez le destinataire.");
                            if (!comptes.TryGetValue(choisi, out Compte? cc) || !cc.Actif || !rolesComptes.TryGetValue(choisi, out HashSet<string>? rs) || !rs.Contains(t.CT_ROLEDEST))
                                return Refus(d, rep, "Le destinataire choisi n'a pas le rôle attendu (" + t.CT_ROLEDEST + ").");
                            destinataire = choisi;
                            break;
                        case "A":
                            destinataire = l?.Attribueur;
                            if (destinataire == null) return Refus(d, rep, "Cette étape n'a pas d'attribuant connu : l'action ne peut pas déterminer le destinataire.");
                            break;
                        case "P":
                            Ligne? ref1 = lignes.Where(x => x.Etape == t.CT_ETAPEREF).OrderByDescending(x => x.Index).FirstOrDefault();
                            if (ref1 == null) return Refus(d, rep, "Aucune étape précédente à laquelle renvoyer la requête.");
                            destinataire = ref1.Executant;
                            break;
                    }
                    if (!comptes.TryGetValue(destinataire!.Value, out Compte? cd) || !cd.Actif) return Refus(d, rep, "Le destinataire n'a plus de compte actif.");
                }

                // ligne source
                string nomActeur = moi.Nom;
                if (l != null)
                {
                    string statut = t.CT_CLOTURE == "O" || t.CT_ACTION == "V" ? "VALIDEE" : t.CT_ACTION == "R" ? "REJETEE" : (t.CT_CIBLE != null ? "TERMINEE" : "SOUMISE");
                    bool fermer = statut != "SOUMISE";
                    string obs = t.CT_ACTEUR == "E" ? commentaire : "";
                    Req(d,
                        "UPDATE dbo.REQREQUETEETAPE SET AT_STATUT = @S, " +
                        "AT_OBSERVATION = CASE WHEN @O = '' THEN AT_OBSERVATION ELSE ENCRYPTBYPASSPHRASE(@K, CAST(@O AS varchar(1000))) END, " + // varchar comme l'existant (sinon le texte est chiffre en Unicode)
                        "AT_DATECLOTUREETAPE = CASE WHEN @F = 1 THEN @D ELSE AT_DATECLOTUREETAPE END WHERE AT_INDEXETAPE = @I; SELECT 1",
                        ("@S", statut), ("@O", obs), ("@K", d.vogCleCryptage), ("@F", fermer ? 1 : 0), ("@D", auj), ("@I", l.Index));
                }

                if (renvoiApresNonRecevable) Req(d, "UPDATE dbo.REQREQUETE SET RS_CODESTATUTRECEVABILITE = NULL WHERE RQ_CODEREQUETE = @R; SELECT 1", ("@R", codeRequete)); //04/12/2026 jijo : le responsable donnera un nouvel avis

                string? indexNouvelle = null;
                if (t.CT_CIBLE != null)
                {
                    DateTime finRequete = Dt(rr, "RQ_DATEFINTRAITEMENTREQUETE");
                    DateTime fin = AnalyserDate(dem.DATE_FIN) ?? (finRequete > auj ? finRequete.Date : auj.AddDays(5));
                    if (fin < auj) return Refus(d, rep, "La date de fin de traitement ne peut pas être antérieure à aujourd'hui.");
                    int agence;
                    if (l != null) agence = l.Agence;
                    else
                    {
                        DataSet ag = Req(d, "SELECT AG_CODEAGENCE FROM dbo.REQCOMPTEUTILISATEUR WHERE CU_CODECOMPTEUTULISATEUR = @C", ("@C", rr["CU_CODECOMPTEUTULISATEUR"]));
                        agence = ag.Tables[0].Rows.Count > 0 ? Convert.ToInt32(ag.Tables[0].Rows[0][0]) : 1000;
                    }
                    string etapeLibelle = def.Etapes.FirstOrDefault(e => e.RE_CODEETAPE == t.CT_CIBLE)?.RE_LIBELLEETAPE ?? t.CT_CIBLE.ToString()!;
                    string description = t.CT_ACTION == "R"
                        ? "[Rejet par " + nomActeur + "] " + commentaire
                        : (commentaire.Length > 0 ? (renvoiApresNonRecevable ? "[Complément du chargé de réclamation] " : "") + commentaire : "Étape « " + etapeLibelle + " » confiée par " + nomActeur + " (circuit de traitement)."); //04/12/2026 jijo (prefixe)
                    object nouveau = Req(d, "SELECT ISNULL(MAX(AT_INDEXETAPE), 0) + 1 FROM dbo.REQREQUETEETAPE").Tables[0].Rows[0][0];
                    Req(d,
                        "INSERT INTO dbo.REQREQUETEETAPE (AT_INDEXETAPE, AG_CODEAGENCE, RQ_CODEREQUETE, CU_CODECOMPTEUTULISATEURAGENTENCHARGE, RE_CODEETAPE, AT_NUMEROORDRE, AT_DESCRIPTION, RQ_DATESAISIE, " +
                        "AT_DATEDEBUTTRAITEMENTETAPE, AT_DATEFINTRAITEMENTETAPE, AT_DATECLOTUREETAPE, NS_CODENIVEAUSATISFACTION, AT_OBSERVATION, AT_NOMRAPPORT, AT_ACTIF, AT_ATTRIBUEUR, AT_STATUT) " +
                        "VALUES (@I, @AG, @R, @CU, @E, 0, ENCRYPTBYPASSPHRASE(@K, CAST(@DESC AS varchar(1000))), @SAISIE, @DEB, @FIN, '19000101', NULL, NULL, NULL, @ACTIF, @ME, 'EN_COURS'); SELECT 1",
                        ("@I", nouveau), ("@AG", agence), ("@R", codeRequete), ("@CU", destinataire!.Value), ("@E", t.CT_CIBLE.Value), ("@K", d.vogCleCryptage), ("@DESC", description),
                        ("@SAISIE", auj), ("@DEB", auj), ("@FIN", fin), ("@ACTIF", string.IsNullOrEmpty(l?.Actif) ? null : l!.Actif), ("@ME", me));
                    indexNouvelle = Convert.ToDecimal(nouveau).ToString(CultureInfo.InvariantCulture);
                    try
                    {
                        EmailPret? e = notifications.PreparerEmailCircuit(d, indexNouvelle, comptes[destinataire.Value].Email, t.CT_ACTION == "R" ? commentaire : (commentaire.Length > 0 ? commentaire : null));
                        if (e != null) emails.Add(e);
                    }
                    catch (Exception ex) { Log.Error("Circuit : e-mail au destinataire non prepare : ", ex); }
                }
                else if (t.CT_CLOTURE == "O")
                {
                    Req(d, "UPDATE dbo.REQREQUETEETAPE SET AT_DATECLOTUREETAPE = @D WHERE RQ_CODEREQUETE = @R AND AT_DATECLOTUREETAPE <= '19000102'; " +
                           "UPDATE dbo.REQREQUETE SET RQ_DATECLOTUREREQUETE = @D, RQ_OBSERVATIONCLOTUREDEFINITIVE = @O WHERE RQ_CODEREQUETE = @R; SELECT 1",
                        ("@D", auj), ("@R", codeRequete), ("@O", commentaire));
                    try
                    {
                        EmailPret? e = notifications.PreparerEmailClient(d, NotificationsEmailService.FIN, codeRequete.ToString(CultureInfo.InvariantCulture));
                        if (e != null) emails.Add(e);
                    }
                    catch (Exception ex) { Log.Error("Circuit : e-mail de cloture au client non prepare : ", ex); }
                    //04/12/2026 jijo debut : « Recevoir le resultat » : le Charge qui a oriente la requete doit en prendre connaissance (ecran Circuit + e-mail)
                    Ligne? premiereLigne = lignes.OrderBy(x => x.Index).FirstOrDefault();
                    if (premiereLigne?.Attribueur != null && comptes.TryGetValue(premiereLigne.Attribueur.Value, out Compte? charge))
                    {
                        Req(d,
                            "IF EXISTS (SELECT 1 FROM dbo.REQCIRCUITRESULTAT WHERE RQ_CODEREQUETE = @R) UPDATE dbo.REQCIRCUITRESULTAT SET CU_CODECOMPTEUTULISATEUR = @C, RR_DATE = GETDATE(), RR_LU = 'N', RR_DATELECTURE = NULL WHERE RQ_CODEREQUETE = @R " +
                            "ELSE INSERT INTO dbo.REQCIRCUITRESULTAT (RQ_CODEREQUETE, CU_CODECOMPTEUTULISATEUR) VALUES (@R, @C); SELECT 1", ("@R", codeRequete), ("@C", charge.Code));
                        if (l != null)
                            try
                            {
                                string resultat = commentaire.Length > 0 ? commentaire : (lignes.OrderByDescending(x => x.Index).Select(x => x.Observation).FirstOrDefault(x => x.Length > 0) ?? "");
                                EmailPret? e = notifications.PreparerEmailCircuit(d, l.Index.ToString(CultureInfo.InvariantCulture), charge.Email, resultat.Length > 0 ? resultat : "(aucun commentaire)", NotificationsEmailService.CIRCUITRES);
                                if (e != null) emails.Add(e);
                            }
                            catch (Exception ex) { Log.Error("Circuit : e-mail du resultat au charge non prepare : ", ex); }
                    }
                    //04/12/2026 jijo fin
                }
                else if (l != null && l.Attribueur.HasValue && comptes.TryGetValue(l.Attribueur.Value, out Compte? att))
                {
                    // soumission : l'attribuant doit valider ou rejeter
                    try
                    {
                        EmailPret? e = notifications.PreparerEmailCircuit(d, l.Index.ToString(CultureInfo.InvariantCulture), att.Email, commentaire.Length > 0 ? commentaire : null);
                        if (e != null) emails.Add(e);
                    }
                    catch (Exception ex) { Log.Error("Circuit : e-mail a l'attribuant non prepare : ", ex); }
                }

                //04/12/2026 jijo debut : DEV-08 - trace de l'action (auteur, date, destinataire, commentaire)
                decimal? indexJournal = l != null ? l.Index : (indexNouvelle != null ? decimal.Parse(indexNouvelle, CultureInfo.InvariantCulture) : (decimal?)null);
                decimal? destJournal = destinataire ?? (t.CT_CIBLE == null && t.CT_CLOTURE != "O" ? l?.Attribueur : null);
                Journaliser(d, codeRequete, indexJournal, t.CT_CLOTURE == "O" ? "K" : t.CT_ACTION, t.CT_LIBELLE, me, destJournal, commentaire, t.CT_CIBLE != null); //04/12/2026 jijo (consigne : le texte adresse a l'acteur suivant)
                //04/12/2026 jijo fin
                Log.Info("Circuit : compte " + appelant + " - « " + t.CT_LIBELLE + " » sur la requete " + codeRequete + (indexNouvelle != null ? " (nouvelle ligne " + indexNouvelle + ")" : "") + ".");
                d.pvgTerminerTransaction(false);
                try { notifications.Expedier(emails); } catch (Exception ex) { Log.Error("Circuit : envoi des e-mails en echec : ", ex); }
                rep.clsResultat = Resultat(true, t.CT_CLOTURE == "O" ? "Requête clôturée." : "Action effectuée : " + t.CT_LIBELLE + ".");
                return rep;
            }
            catch (Exception ex)
            {
                try { d.pvgTerminerTransaction(true); } catch { }
                Log.Error("Circuit : execution d'une action en echec : ", ex);
                rep.clsResultat = Resultat(false, "Une erreur est survenue. Veuillez réessayer plus tard.");
                return rep;
            }
        }
    }
}
