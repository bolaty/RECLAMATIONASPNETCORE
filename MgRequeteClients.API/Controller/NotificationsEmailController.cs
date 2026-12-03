using MgRequeteClients.API.Service;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;

namespace MgRequeteClients.API.Controller
{
    /// <summary>
    /// DEV-07 / MAJ-03 : ecran Parametres, partie e-mails (modeles a variables entre crochets) et relances automatiques.
    /// Meme convention que les autres endpoints : corps {Objets:[{...}]}, reponse {pvgXxxResult:[{...}]}.
    /// Reserve aux ADMIN LOCAL / ADMIN RESEAU (verifie cote serveur).
    /// </summary>
    [Route("RequeteClientsClasse.svc/")]
    public class NotificationsEmailController : ControllerBase
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<NotificationsEmailController> _logger;

        public NotificationsEmailController(IConfiguration configuration, ILogger<NotificationsEmailController> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        private static ContentResult Json(string nom, object resultat)
        {
            var json = JsonConvert.SerializeObject(new Dictionary<string, object> { { nom, resultat } }, Formatting.Indented);
            return new ContentResult { Content = json, ContentType = "application/json" };
        }

        /// <summary>Lecture des modeles d'e-mails et des reglages de relance.</summary>
        [HttpPost("pvgChargerParametresNotifications")]
        public IActionResult pvgChargerParametresNotifications([FromBody] RequeteClientsClasseController.ObjetsWrapper<clsParamNotif> data)
        {
            if (data?.Objets == null || data.Objets.Count == 0) return BadRequest("Paramètre Objets manquant ou vide.");
            try
            {
                var rep = new NotificationsEmailService(_configuration).Parametres(AuthApi.Appelant(HttpContext, data.Objets[0].CU_APPELANT), false, null); //03/12/2026 jijo  DEV-11 : le compte vient de la session, plus du navigateur
                return Json("pvgChargerParametresNotificationsResult", new[] { rep });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgChargerParametresNotifications");
                return StatusCode(500, new { Erreur = "Erreur interne." });
            }
        }

        /// <summary>Enregistrement des modeles d'e-mails et des reglages de relance.</summary>
        [HttpPost("pvgEnregistrerParametresNotifications")]
        public IActionResult pvgEnregistrerParametresNotifications([FromBody] RequeteClientsClasseController.ObjetsWrapper<clsParamNotif> data)
        {
            if (data?.Objets == null || data.Objets.Count == 0) return BadRequest("Paramètre Objets manquant ou vide.");
            try
            {
                var d = data.Objets[0];
                var rep = new NotificationsEmailService(_configuration).Parametres(AuthApi.Appelant(HttpContext, d.CU_APPELANT), true, d); //03/12/2026 jijo  DEV-11 : le compte vient de la session, plus du navigateur
                return Json("pvgEnregistrerParametresNotificationsResult", new[] { rep });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgEnregistrerParametresNotifications");
                return StatusCode(500, new { Erreur = "Erreur interne." });
            }
        }
    }
}
