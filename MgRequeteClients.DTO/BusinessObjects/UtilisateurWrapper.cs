using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MgRequeteClients.DTO.BusinessObjects
{
    public class UtilisateurWrapper
    {
        public List<clsReqcompteutilisateur> Objets { get; set; }

    }
    public class RequtilisateurdroitparametreWrapper
    {
        public List<MgRequeteClients.DTO.BusinessObjects.clsRequtilisateurdroitparametre> Objet { get; set; }

    }
    public class ObjetsEnvoiListeWrapper
    {
        public List<clsObjetEnvoiListe> Objets { get; set; }

    }
}
