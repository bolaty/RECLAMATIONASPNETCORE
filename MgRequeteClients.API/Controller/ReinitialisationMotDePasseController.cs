using MgRequeteClients.API.Service;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;

namespace MgRequeteClients.API.Controller
{
    /// <summary>
    /// DEV-12 : reinitialisation du mot de passe par lien (le point d'entree de la demande reste pvgPasswordRequest).
    /// Meme convention que les autres endpoints : corps {Objets:[{...}]}, reponse {pvgXxxResult:[{...}]}.
    /// </summary>
    [Route("RequeteClientsClasse.svc/")]
    public class ReinitialisationMotDePasseController : ControllerBase
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<ReinitialisationMotDePasseController> _logger;

        public ReinitialisationMotDePasseController(IConfiguration configuration, ILogger<ReinitialisationMotDePasseController> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        private ReinitialisationMotDePasseService Service() => new ReinitialisationMotDePasseService(_configuration, _logger);

        private static ContentResult Json(string nom, object resultat)
        {
            var json = JsonConvert.SerializeObject(new Dictionary<string, object> { { nom, resultat } }, Formatting.Indented);
            return new ContentResult { Content = json, ContentType = "application/json" };
        }

        /// <summary>Le lien recu est-il encore valide ? Renvoie aussi si la complexite du mot de passe est activee.</summary>
        [HttpPost("pvgVerifierLienMotDePasse")]
        public IActionResult pvgVerifierLienMotDePasse([FromBody] RequeteClientsClasseController.ObjetsWrapper<clsReinitMdp> data)
        {
            if (data?.Objets == null || data.Objets.Count == 0) return BadRequest("Paramètre Objets manquant ou vide.");
            try
            {
                var resultat = Service().VerifierLien(data.Objets[0].JETON, out string complexe);
                return Json("pvgVerifierLienMotDePasseResult", new[] { new clsReinitMdp { clsResultat = resultat, MDP_COMPLEXE = complexe } });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgVerifierLienMotDePasse");
                return StatusCode(500, new { Erreur = "Erreur interne." });
            }
        }

        /// <summary>Change le mot de passe a partir du lien (usage unique).</summary>
        [HttpPost("pvgReinitialiserMotDePasse")]
        public IActionResult pvgReinitialiserMotDePasse([FromBody] RequeteClientsClasseController.ObjetsWrapper<clsReinitMdp> data)
        {
            if (data?.Objets == null || data.Objets.Count == 0) return BadRequest("Paramètre Objets manquant ou vide.");
            try
            {
                var resultat = Service().Reinitialiser(data.Objets[0].JETON, data.Objets[0].CU_MOTDEPASSE);
                return Json("pvgReinitialiserMotDePasseResult", new[] { new clsReinitMdp { clsResultat = resultat } });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgReinitialiserMotDePasse");
                return StatusCode(500, new { Erreur = "Erreur interne." });
            }
        }

        /// <summary>Ecran Parametres : lecture (reserve aux ADMIN LOCAL / ADMIN RESEAU).</summary>
        [HttpPost("pvgChargerParametresMotDePasse")]
        public IActionResult pvgChargerParametresMotDePasse([FromBody] RequeteClientsClasseController.ObjetsWrapper<clsReinitMdp> data)
        {
            if (data?.Objets == null || data.Objets.Count == 0) return BadRequest("Paramètre Objets manquant ou vide.");
            try
            {
                var rep = Service().Parametres(AuthApi.Appelant(HttpContext, data.Objets[0].CU_APPELANT), false, null, "", ""); //03/12/2026 jijo  DEV-11 : le compte vient de la session, plus du navigateur
                return Json("pvgChargerParametresMotDePasseResult", new[] { rep });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgChargerParametresMotDePasse");
                return StatusCode(500, new { Erreur = "Erreur interne." });
            }
        }

        /// <summary>Ecran Parametres : enregistrement (reserve aux ADMIN LOCAL / ADMIN RESEAU).</summary>
        [HttpPost("pvgEnregistrerParametresMotDePasse")]
        public IActionResult pvgEnregistrerParametresMotDePasse([FromBody] RequeteClientsClasseController.ObjetsWrapper<clsReinitMdp> data)
        {
            if (data?.Objets == null || data.Objets.Count == 0) return BadRequest("Paramètre Objets manquant ou vide.");
            try
            {
                var d = data.Objets[0];
                var rep = Service().Parametres(AuthApi.Appelant(HttpContext, d.CU_APPELANT), true, d.MDP_DUREE, d.MDP_COMPLEXE, d.MDP_URLFRONT, d.LIEN_OPERATEUR, d.LIEN_CLIENT, d.ATT_SERIE);
                return Json("pvgEnregistrerParametresMotDePasseResult", new[] { rep });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgEnregistrerParametresMotDePasse");
                return StatusCode(500, new { Erreur = "Erreur interne." });
            }
        }
    }
}
