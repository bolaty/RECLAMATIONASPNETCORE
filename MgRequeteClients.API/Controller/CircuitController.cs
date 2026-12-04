using MgRequeteClients.API.Service;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;

namespace MgRequeteClients.API.Controller
{
    /// <summary>
    /// DEV-02 : circuit de traitement parametrable. Meme convention que les autres endpoints : corps {Objets:[{...}]}, reponse {pvgXxxResult:[{...}]}.
    /// Le compte appelant vient de la session (AuthApi.Appelant) ; les droits (administrateur, role, acteur de la transition) sont verifies cote serveur.
    /// </summary>
    [Route("RequeteClientsClasse.svc/")]
    public class CircuitController : ControllerBase
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<CircuitController> _logger;

        public CircuitController(IConfiguration configuration, ILogger<CircuitController> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        private static ContentResult Json(string nom, object resultat)
        {
            var json = JsonConvert.SerializeObject(new Dictionary<string, object> { { nom, resultat } }, Formatting.Indented);
            return new ContentResult { Content = json, ContentType = "application/json" };
        }

        private IActionResult Executer(RequeteClientsClasseController.ObjetsWrapper<clsCircuit> data, string nom, Func<CircuitService, clsCircuit, string, clsCircuit> action)
        {
            if (data?.Objets == null || data.Objets.Count == 0) return BadRequest("Paramètre Objets manquant ou vide.");
            try
            {
                clsCircuit d = data.Objets[0];
                clsCircuit rep = action(new CircuitService(_configuration), d, AuthApi.Appelant(HttpContext, d.CU_APPELANT));
                return Json(nom + "Result", new[] { rep });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans " + nom);
                return StatusCode(500, new { Erreur = "Erreur interne." });
            }
        }

        /// <summary>Etat du circuit pour l'appelant (actif ? roles ? droit d'utiliser l'ecran). DETAIL = true : definition et comptes pour un administrateur.</summary>
        [HttpPost("pvgCircuitCharger")]
        public IActionResult pvgCircuitCharger([FromBody] RequeteClientsClasseController.ObjetsWrapper<clsCircuit> data) =>
            Executer(data, "pvgCircuitCharger", (s, d, appelant) => s.Charger(appelant, d.DETAIL == true));

        /// <summary>Enregistrement du circuit (administrateurs).</summary>
        [HttpPost("pvgCircuitEnregistrer")]
        public IActionResult pvgCircuitEnregistrer([FromBody] RequeteClientsClasseController.ObjetsWrapper<clsCircuit> data) =>
            Executer(data, "pvgCircuitEnregistrer", (s, d, appelant) => s.Enregistrer(appelant, d));

        /// <summary>Requetes a traiter ou a suivre par l'appelant.</summary>
        [HttpPost("pvgCircuitBoite")]
        public IActionResult pvgCircuitBoite([FromBody] RequeteClientsClasseController.ObjetsWrapper<clsCircuit> data) =>
            Executer(data, "pvgCircuitBoite", (s, d, appelant) => s.Boite(appelant, d.CLOTUREES == "O", d.AGENCE_FILTRE)); //04/12/2026 jijo (etait : s.Boite(appelant) ; AGENCE_FILTRE = combo agence de l'administrateur reseau)

        /// <summary>04/12/2026 jijo (DEV-08) : commentaire libre sur une requete en cours (RQ_CODEREQUETE, COMMENTAIRE, AT_INDEXETAPE et CU_DESTINATAIRE facultatifs).</summary>
        [HttpPost("pvgCircuitCommenter")]
        public IActionResult pvgCircuitCommenter([FromBody] RequeteClientsClasseController.ObjetsWrapper<clsCircuit> data) =>
            Executer(data, "pvgCircuitCommenter", (s, d, appelant) => s.Commenter(appelant, d));

        /// <summary>04/12/2026 jijo : rapport de l'executant sans fichier (RQ_CODEREQUETE, AT_INDEXETAPE, COMMENTAIRE) : le fichier est facultatif, comme en mode classique.</summary>
        [HttpPost("pvgCircuitRapport")]
        public IActionResult pvgCircuitRapport([FromBody] RequeteClientsClasseController.ObjetsWrapper<clsCircuit> data) =>
            Executer(data, "pvgCircuitRapport", (s, d, appelant) => s.Rapport(appelant, d));

        /// <summary>Execute une action du circuit sur une requete.</summary>
        [HttpPost("pvgCircuitAction")]
        public IActionResult pvgCircuitAction([FromBody] RequeteClientsClasseController.ObjetsWrapper<clsCircuit> data) =>
            Executer(data, "pvgCircuitAction", (s, d, appelant) => s.Executer(appelant, d));
    }
}
