using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MgRequeteClients.Common.Base;

namespace MgRequeteClients.DTO.BusinessObjects
{
    public class clsParametreglobale : clsEntitieBase
    {
        private string _PP_CODEPARAMETRE = "";
        private string _AG_CODEAGENCE = "";
        private string _RQ_DATEDEBUT = "01/01/1900";
        private string _RQ_DATEFIN = "01/01/1900";
        private string _CU_CODECOMPTEUTULISATEUR = "";
        private string _TYPEETAT = "";
        private string _EX_EXERCICE = "";
        private string _SO_CODESOCIETE = "";
        private string _OP_CODEOPERATEUR = "";
        private string _ZN_CODEZONE = "";
        private string _MO_CODEMOIS = "";
        private string _PE_CODEPERIODICITE = "";
        private string _CU_LOGINOLD = "";
        private string _CU_MOTDEPASSEOLD = "";
        private string _TU_CODETYPEUTILISATEUR = "";
        private string _CU_MOTDEPASSENEW = "";
        private string _CU_LOGINNEW = "";




        private clsResultat _clsResultat;
        private clsObjetEnvoi _clsObjetEnvoi;
        public string TU_CODETYPEUTILISATEUR
        {
            get { return _TU_CODETYPEUTILISATEUR; }
            set { _TU_CODETYPEUTILISATEUR = value; }
        }
        public string CU_MOTDEPASSENEW
        {
            get { return _CU_MOTDEPASSENEW; }
            set { _CU_MOTDEPASSENEW = value; }
        }
        public string CU_LOGINNEW
        {
            get { return _CU_LOGINNEW; }
            set { _CU_LOGINNEW = value; }
        }
        public string CU_LOGINOLD
        {
            get { return _CU_LOGINOLD; }
            set { _CU_LOGINOLD = value; }
        }
        public string CU_MOTDEPASSEOLD
        {
            get { return _CU_MOTDEPASSEOLD; }
            set { _CU_MOTDEPASSEOLD = value; }
        }
        public string RQ_DATEDEBUT
        {
            get { return _RQ_DATEDEBUT; }
            set { _RQ_DATEDEBUT = value; }
        }
        public string RQ_DATEFIN
        {
            get { return _RQ_DATEFIN; }
            set { _RQ_DATEFIN = value; }
        }
        public string CU_CODECOMPTEUTULISATEUR
        {
            get { return _CU_CODECOMPTEUTULISATEUR; }
            set { _CU_CODECOMPTEUTULISATEUR = value; }
        }
        public string TYPEETAT
        {
            get { return _TYPEETAT; }
            set { _TYPEETAT = value; }
        }
        public string MO_CODEMOIS
        {
            get { return _MO_CODEMOIS; }
            set { _MO_CODEMOIS = value; }
        }
        public string PP_CODEPARAMETRE
        {
            get { return _PP_CODEPARAMETRE; }
            set { _PP_CODEPARAMETRE = value; }
        }
        public string PE_CODEPERIODICITE
        {
            get { return _PE_CODEPERIODICITE; }
            set { _PE_CODEPERIODICITE = value; }
        }
        public clsResultat clsResultat
        {
            get { return _clsResultat; }
            set { _clsResultat = value; }
        }
        public clsObjetEnvoi clsObjetEnvoi
        {
            get { return _clsObjetEnvoi; }
            set { _clsObjetEnvoi = value; }
        }

        public string EX_EXERCICE
        {
            get { return _EX_EXERCICE; }
            set { _EX_EXERCICE = value; }
        }


        

        public string SO_CODESOCIETE
        {
            get { return _SO_CODESOCIETE; }
            set { _SO_CODESOCIETE = value; }
        }
        public string AG_CODEAGENCE
        {
            get { return _AG_CODEAGENCE; }
            set { _AG_CODEAGENCE = value; }
        }
        public string ZN_CODEZONE
        {
            get { return _ZN_CODEZONE; }
            set { _ZN_CODEZONE = value; }
        }
       
        public string OP_CODEOPERATEUR
        {
            get { return _OP_CODEOPERATEUR; }
            set { _OP_CODEOPERATEUR = value; }
        }



        public clsParametreglobale() { }

        public clsParametreglobale(string TU_CODETYPEUTILISATEUR, string CU_MOTDEPASSENEW, string CU_LOGINNEW, string CU_LOGINOLD, string CU_MOTDEPASSEOLD, string PE_CODEPERIODICITE, string ZN_CODEZONE, string MO_CODEMOIS, string TYPEETAT, string OP_CODEOPERATEUR, string RQ_DATEDEBUT, string RQ_DATEFIN, string CU_CODECOMPTEUTULISATEUR, string SO_CODESOCIETE, string AG_CODEAGENCE, string EX_EXERCICE, string PP_CODEPARAMETRE)
        {
            this.SO_CODESOCIETE = SO_CODESOCIETE;
            this.AG_CODEAGENCE = AG_CODEAGENCE;
            this.EX_EXERCICE = EX_EXERCICE;
            this.ZN_CODEZONE = ZN_CODEZONE;
            this.PP_CODEPARAMETRE = PP_CODEPARAMETRE;
            this.RQ_DATEDEBUT = RQ_DATEDEBUT;
            this.RQ_DATEFIN = RQ_DATEFIN;
            this.CU_CODECOMPTEUTULISATEUR = CU_CODECOMPTEUTULISATEUR;
            this.TYPEETAT = TYPEETAT;
            this.OP_CODEOPERATEUR = OP_CODEOPERATEUR;
            this.MO_CODEMOIS = MO_CODEMOIS;
            this.PE_CODEPERIODICITE = PE_CODEPERIODICITE;
            this.CU_LOGINOLD = CU_LOGINOLD;
            this.CU_MOTDEPASSEOLD = CU_MOTDEPASSEOLD;
            this.TU_CODETYPEUTILISATEUR = TU_CODETYPEUTILISATEUR;
            this.CU_MOTDEPASSENEW = CU_MOTDEPASSENEW;
            this.CU_LOGINNEW = CU_LOGINNEW;
        }

        public clsParametreglobale(clsParametreglobale clsParametreglobale)
        {
            SO_CODESOCIETE = clsParametreglobale.SO_CODESOCIETE;
            AG_CODEAGENCE = clsParametreglobale.AG_CODEAGENCE;
            ZN_CODEZONE = clsParametreglobale.ZN_CODEZONE;
            EX_EXERCICE = clsParametreglobale.EX_EXERCICE;
            PP_CODEPARAMETRE = clsParametreglobale.PP_CODEPARAMETRE;
            RQ_DATEDEBUT = clsParametreglobale.RQ_DATEDEBUT;
            RQ_DATEFIN = clsParametreglobale.RQ_DATEFIN;
            CU_CODECOMPTEUTULISATEUR = clsParametreglobale.CU_CODECOMPTEUTULISATEUR;
            TYPEETAT = clsParametreglobale.TYPEETAT;
            OP_CODEOPERATEUR = clsParametreglobale.OP_CODEOPERATEUR;
            MO_CODEMOIS = clsParametreglobale.MO_CODEMOIS;
            PE_CODEPERIODICITE = clsParametreglobale.PE_CODEPERIODICITE;
            CU_LOGINOLD = clsParametreglobale.CU_LOGINOLD;
            CU_MOTDEPASSEOLD = clsParametreglobale.CU_MOTDEPASSEOLD;
            TU_CODETYPEUTILISATEUR = clsParametreglobale.TU_CODETYPEUTILISATEUR;
            CU_MOTDEPASSENEW = clsParametreglobale.CU_MOTDEPASSENEW;
            CU_LOGINNEW = clsParametreglobale.CU_LOGINNEW;
            this.clsResultat = clsParametreglobale.clsResultat;
            this.clsObjetEnvoi = clsParametreglobale.clsObjetEnvoi;
        }
    }
}
