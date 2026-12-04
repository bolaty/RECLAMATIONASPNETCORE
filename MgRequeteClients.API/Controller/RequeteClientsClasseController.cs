//using System.Security.Cryptography.Xml;
using System.Data;
using System.Linq;
using MgRequeteClients.API.Service;
using MgRequeteClients.DTO.BusinessObjects;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace MgRequeteClients.API.Controller
{
    [Route("RequeteClientsClasse.svc/")]
    
    public class RequeteClientsClasseController : ControllerBase
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<RequeteClientsClasseController> _logger;
        private readonly IWebHostEnvironment _env;
        private readonly SessionApiService _sessions; //03/12/2026 jijo  DEV-11 (limite 1) : sessions de l'API

        
        public RequeteClientsClasseController(IConfiguration configuration, ILogger<RequeteClientsClasseController> logger, IWebHostEnvironment env, SessionApiService sessions)
        {
            _configuration = configuration;
            _logger = logger;
            _env = env;
            _sessions = sessions; //03/12/2026 jijo
        }

        //03/12/2026 jijo debut
        /// <summary>
        /// DEV-11 (limite 1) : droits verifies cote serveur pour la creation / modification des comptes (jusqu'ici seulement masques dans l'ecran).
        /// Compte operateur (type 0001) : droit 7 « creation d'un operateur ». Compte client (type 0002) : droit 8 « creation d'un client »,
        /// sauf un client qui modifie son propre compte. Pour un compte existant le type est relu en base (celui du corps de la requete n'est pas cru).
        /// </summary>
        private string? ControlerDroitsComptes(IEnumerable<clsReqcompteutilisateur> objets)
        {
            foreach (var o in objets)
            {
                bool codeValide = decimal.TryParse(o.CU_CODECOMPTEUTULISATEUR, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out decimal cible);
                string? typeCible = codeValide ? _sessions.TypeCompte(cible) : null;
                typeCible ??= o.TU_CODETYPEUTILISATEUR;
                bool operateur = typeCible == "0001";
                int droit = operateur ? 7 : 8;
                string message = operateur
                    ? "Accès refusé : vous n'avez pas le droit « création d'un opérateur »."
                    : "Accès refusé : vous n'avez pas le droit « création d'un client ».";
                string? refus = AuthApi.Verifier(HttpContext, _sessions, "pvgMajUtilisateurs", cu =>
                    _sessions.PossedeDroit(cu, droit) || (!operateur && codeValide && cu == cible), message);
                if (refus != null) return refus;
            }
            return null;
        }
        //03/12/2026 jijo fin

        public class ObjetsWrapper<T>
        {
            public List<T> Objets { get; set; }
        }

        public string PP_CODEPARAMETRE { get; set; }


        [HttpPost("pvgMajUtilisateurs")]
        public ActionResult<MgRequeteClients.DTO.BusinessObjects.clsReqcompteutilisateur> MajUtilisateurs([FromBody] UtilisateurWrapper input )
        {
            if (input?.Objets == null || input.Objets.Count == 0)
            {
                return BadRequest("La liste des utilisateurs est vide.");
            }

            //03/12/2026 jijo
            string? refusDroit = ControlerDroitsComptes(input.Objets);
            if (refusDroit != null) return Content(AuthApi.RefusResultat("pvgMajUtilisateursResult", refusDroit), "application/json");
            //03/12/2026 jijo

            try
            {
                _logger.LogInformation("Endpoint appelé");
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgMajUtilisateurs(input.Objets);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgMajUtilisateursResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Une erreur s'est produite : {ex.Message}");
            }
        }

        [HttpPost("pvgChargerDansDataSetNature")]
        public ActionResult<List<clsReqcompteutilisateur>> pvgChargerDansDataSetNature([FromBody] ObjetsEnvoiListeWrapper data)
        {
            if (data == null || data.Objets == null || data.Objets.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgChargerDansDataSetNature(data.Objets);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgChargerDansDataSetNatureResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgChargerDansDataSetNature");
                return StatusCode(500, $"Erreur serveur : {ex.Message}");
            }
        }
        [HttpPost("pvgDeSACTIVATION")]
        public ActionResult<List<clsReqcompteutilisateur>> DeSACTIVATION([FromBody] ObjetsEnvoiListeWrapper data)
        {
            if (data == null || data.Objets == null || data.Objets.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgDeSACTIVATION(data.Objets);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgDeSACTIVATIONResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgDeSACTIVATION");
                return StatusCode(500, $"Erreur serveur : {ex.Message}");
            }
        }
        [HttpPost("pvgListeUtilisateurs")]
        public ActionResult<List<clsReqcompteutilisateur>> ListeUtilisateurs([FromBody] ObjetsEnvoiListeWrapper data)
        {
            if (data == null || data.Objets == null || data.Objets.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgListeUtilisateurs(data.Objets);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgListeUtilisateursResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgListeUtilisateurs");
                return StatusCode(500, $"Erreur serveur : {ex.Message}");
            }
        }
        
        [HttpPost("pvgListeUtilisateursDesactive")]
        public ActionResult<List<clsReqcompteutilisateur>> pvgListeUtilisateursDesactive([FromBody] ObjetsEnvoiListeWrapper data)
        {
            if (data == null || data.Objets == null || data.Objets.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgListeUtilisateursDesactive(data.Objets);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgListeUtilisateursDesactiveResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgListeUtilisateursDesactive");
                return StatusCode(500, $"Erreur serveur : {ex.Message}");
            }
        }
        [HttpPost("pvgListeUtilisateursRecherche")]
        public ActionResult<List<clsReqcompteutilisateur>> ListeUtilisateursRecherche([FromBody] ObjetsEnvoiListeWrapper data)
        {
            if (data == null || data.Objets == null || data.Objets.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgListeUtilisateursRecherche(data.Objets);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgListeUtilisateursRechercheResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgListeUtilisateursRecherche");
                return StatusCode(500, $"Erreur serveur : {ex.Message}");
            }
        }

        [HttpPost("pvgListeUtilisateursRechercheParAgence")]
        public ActionResult<List<clsReqcompteutilisateur>> ListeUtilisateursRechercheParAgence([FromBody] ObjetsEnvoiListeWrapper data)
        {
            if (data == null || data.Objets == null || data.Objets.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgListeUtilisateursRechercheParAgence(data.Objets);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgListeUtilisateursRechercheParAgenceResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgListeUtilisateursRechercheParAgence");
                return StatusCode(500, $"Erreur serveur : {ex.Message}");
            }
        }
        
        [HttpPost("pvgReqtyperequeteCombo")]
        public ActionResult<List<clsReqtyperequete>> ReqtyperequeteCombo([FromBody] ObjetsEnvoiListeWrapper data)
        {
            if (data == null || data.Objets == null || data.Objets.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgReqtyperequeteCombo(data.Objets);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgReqtyperequeteComboResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgReqtyperequeteCombo");
                return StatusCode(500, $"Erreur serveur : {ex.Message}");
            }
        }

        [HttpPost("pvgReqmodecollecteCombo")]
        public ActionResult<List<clsReqtyperequete>> ReqmodecollecteCombo([FromBody] ObjetsEnvoiListeWrapper data)
        {
            if (data == null || data.Objets == null || data.Objets.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgReqmodecollecteCombo(data.Objets);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgReqmodecollecteComboResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgReqmodecollecteComboCombo");
                return StatusCode(500, $"Erreur serveur : {ex.Message}");
            }
        }


        [HttpPost("pvgReqstatutrecevabiliteCombo")]
        public ActionResult<List<clsReqstatutrecevabilite>> ReqstatutrecevabiliteCombo([FromBody] ObjetsEnvoiListeWrapper data)
        {
            if (data == null || data.Objets == null || data.Objets.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgReqstatutrecevabiliteCombo(data.Objets);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgReqstatutrecevabiliteComboResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgReqstatutrecevabiliteCombo");
                return StatusCode(500, $"Erreur serveur : {ex.Message}");
            }
        }

        [HttpPost("pvgReqniveausatisfactionCombo")]
        public ActionResult<List<clsReqniveausatisfaction>> ReqniveausatisfactionCombo([FromBody] ObjetsEnvoiListeWrapper data)
        {
            if (data == null || data.Objets == null || data.Objets.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgReqniveausatisfactionCombo(data.Objets);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgReqniveausatisfactionComboResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgReqniveausatisfactionCombo");
                return StatusCode(500, $"Erreur serveur : {ex.Message}");
            }
        }

        [HttpPost("pvgReqAgenceCombo")]
        public ActionResult<List<clsAgence>> ListeReqAgenceCombo([FromBody] ObjetsEnvoiListeWrapper data)
        {
            if (data == null || data.Objets == null || data.Objets.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgReqAgenceCombo(data.Objets);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgReqAgenceComboResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgReqAgenceCombo");
                return StatusCode(500, $"Erreur serveur : {ex.Message}");
            }
        }

        [HttpPost("pvgListeUtilisateursCombo")]
        public ActionResult<List<clsReqcompteutilisateur>> ListeUtilisateursCombo([FromBody] ObjetsEnvoiListeWrapper data)
        {
            if (data == null || data.Objets == null || data.Objets.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgListeUtilisateursCombo(data.Objets);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgListeUtilisateursComboResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgListeUtilisateursCombo");
                return StatusCode(500, $"Erreur serveur : {ex.Message}");
            }
        }

        [HttpPost("pvgLogin")]
        public ActionResult<List<clsReqcompteutilisateur>> Login([FromBody] ObjetsEnvoiListeWrapper data)
        {
            if (data == null || data.Objets == null || data.Objets.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgLogin(data.Objets);
                //03/12/2026 jijo debut
                // DEV-11 (limite 1) : connexion reussie -> ouverture d'une session ; le jeton est renvoye une seule fois, dans CU_CLESESSION
                if (_sessions.Mode != ModeAuth.Off)
                {
                    var ouvert = result?.FirstOrDefault(r => r.clsResultat != null && r.clsResultat.SL_RESULTAT == "TRUE" && !string.IsNullOrEmpty(r.CU_CODECOMPTEUTULISATEUR));
                    if (ouvert != null)
                        ouvert.CU_CLESESSION = _sessions.Creer(ouvert.CU_CODECOMPTEUTULISATEUR, HttpContext.Connection.RemoteIpAddress?.ToString()) ?? "";
                }
                //03/12/2026 jijo fin
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgLoginResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgLogin");
                return StatusCode(500, $"Erreur serveur : {ex.Message}");
            }
        }

        //03/12/2026 jijo debut
        /// <summary>DEV-11 (limite 1) : deconnexion = fermeture de la session cote serveur (le jeton ne sert plus).</summary>
        [HttpPost("pvgDeconnexion")]
        public IActionResult pvgDeconnexion()
        {
            string? jeton = AuthApi.Jeton(HttpContext);
            if (jeton != null) _sessions.Fermer(jeton);
            return Content("{\"pvgDeconnexionResult\":true}", "application/json");
        }
        //03/12/2026 jijo fin

        [HttpPost("pvgUpdateFirstconnexion")]
        public ActionResult<List<clsReqcompteutilisateur>> UpdateFirstConnexion([FromBody] clsParametreglobale request)

        {
            if (string.IsNullOrEmpty(request.CU_LOGINOLD) || string.IsNullOrEmpty(request.CU_MOTDEPASSEOLD))
                return BadRequest("Identifiants actuels manquants.");

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgUpdateFirstconnexion(
                    request.TU_CODETYPEUTILISATEUR,
                    request.CU_MOTDEPASSEOLD,
                    request.CU_LOGINOLD,
                    request.CU_MOTDEPASSENEW,
                    request.CU_LOGINNEW
                );
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgUpdateFirstconnexionResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgUpdateFirstconnexion");
                return StatusCode(500, $"Erreur serveur : {ex.Message}");
            }
        }

        //[HttpPost("pvgUpdateFirstconnexion")]
        //public ActionResult<List<clsReqcompteutilisateur>> UpdateFirstConnexion(
        //[FromQuery] string TU_CODETYPEUTILISATEUR,
        //[FromQuery] string CU_MOTDEPASSEOLD,
        //[FromQuery] string CU_LOGINOLD,
        //[FromQuery] string CU_MOTDEPASSENEW,
        //[FromQuery] string CU_LOGINNEW)
        //{
        //    if (string.IsNullOrEmpty(CU_LOGINOLD) || string.IsNullOrEmpty(CU_MOTDEPASSEOLD))
        //        return BadRequest("Identifiants actuels manquants.");

        //    try
        //    {
        //        var service = new RequeteClientsClasse(_configuration);
        //        var result = service.pvgUpdateFirstconnexion(
        //            TU_CODETYPEUTILISATEUR,
        //            CU_MOTDEPASSEOLD,
        //            CU_LOGINOLD,
        //            CU_MOTDEPASSENEW,
        //            CU_LOGINNEW
        //        );
        //        return Ok(result);
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError(ex, "Erreur dans pvgUpdateFirstconnexion");
        //        return StatusCode(500, $"Erreur serveur : {ex.Message}");
        //    }
        //}

        [HttpPost("pvgMajReqrequete")]
        public ActionResult<clsReqrequete> pvgMajReqrequete([FromBody] ObjetsWrapper<clsReqrequete> data)
        {
            if (data == null || data.Objets == null || data.Objets.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                string appelantCircuit = AuthApi.Appelant(HttpContext, null); //04/12/2026 jijo DEV-02 : compte de la session (avis de recevabilite reserve au responsable du circuit)
                service.AppelantCircuit = appelantCircuit; //04/12/2026 jijo
                var result = service.pvgMajReqrequete(data.Objets);
                //04/12/2026 jijo debut : circuit actif, avis « NON RECEVABLE » : la requete revient au Charge (sans effet sinon)
                if (result?.clsResultat?.SL_RESULTAT == "TRUE" && data.Objets[0].clsObjetEnvoi?.TYPEOPERATION == "1" && data.Objets[0].RS_CODESTATUTRECEVABILITE == "02")
                    new CircuitService(_configuration).ApresAvis(appelantCircuit, data.Objets[0].RQ_CODEREQUETE, data.Objets[0].RQ_OBSERVATIONDELAITRAITEMENTREQUETE);
                //04/12/2026 jijo fin
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgMajReqrequeteResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgMajReqrequete");
                return StatusCode(500, $"Erreur serveur : {ex.Message}");
            }
        }

        [HttpPost("pvgListeReqrequeteRelance")]
        public ActionResult<List<clsReqrequete>> pvgListeReqrequeteRelance([FromBody] ObjetsWrapper<clsObjetEnvoiListe> data)
        {
            if (data?.Objets == null || data.Objets.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgListeReqrequeteRelance(data.Objets);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgListeReqrequeteRelanceResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgListeReqrequeteRelance");
                return StatusCode(500, $"Erreur serveur : {ex.Message}");
            }
        }



        [HttpPost("pvgChargerDansDataSetParOperateurs")]
        public ActionResult<List<clsReqrequete>> pvgChargerDansDataSetParOperateurs([FromBody] ObjetsWrapper<clsObjetEnvoiListe> data)
        {
            if (data?.Objets == null || data.Objets.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgChargerDansDataSetParOperateurs(data.Objets);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgChargerDansDataSetParOperateursResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgChargerDansDataSetParOperateurs");
                return StatusCode(500, $"Erreur serveur : {ex.Message}");
            }
        }

        [HttpPost("pvgChargerDansDataSetParOperateursNotif")]
        public ActionResult<List<clsReqrequete>> pvgChargerDansDataSetParOperateursNotif([FromBody] ObjetsWrapper<clsObjetEnvoiListe> data)
        {
            if (data?.Objets == null || data.Objets.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgChargerDansDataSetParOperateursNotif(data.Objets);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgChargerDansDataSetParOperateursNotifResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgChargerDansDataSetParOperateursNotif");
                return StatusCode(500, $"Erreur serveur : {ex.Message}");
            }
        }

        [HttpPost("pvgEnvoiEmail")]
        public ActionResult<List<clsEnvoiEmail>> pvgEnvoiEmail([FromBody] ObjetsWrapper<clsEnvoiEmail> data)
        {
            if (data?.Objets == null || data.Objets.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgEnvoiEmail(data.Objets);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgEnvoiEmailResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgEnvoiEmail");
                return StatusCode(500, $"Erreur serveur : {ex.Message}");
            }
        }

        [HttpPost("pvgListeReqrequete")]
        public ActionResult<List<clsReqrequete>> pvgListeReqrequete([FromBody] ObjetsWrapper<clsObjetEnvoiListe> data)
        {
            if (data?.Objets == null || data.Objets.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgListeReqrequete(data.Objets);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgListeReqrequeteResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgListeReqrequete");
                return StatusCode(500, $"Erreur serveur : {ex.Message}");
            }
        }


        [HttpPost("pvgMajReqrequeteEtape")]
        public ActionResult<clsReqrequeteetape> pvgMajReqrequeteEtape([FromBody] ObjetsWrapper<clsReqrequeteetape> data)
        {
            if (data?.Objets == null || data.Objets.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgMajReqrequeteEtape(data.Objets);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgMajReqrequeteEtapeResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
               // return Ok(new { Objet = result });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgMajReqrequeteEtape");
                return StatusCode(500, new { Erreur = ex.Message });
            }
        }

        [HttpPost("pvgListeReqrequeteEtape")]
        public ActionResult<List<clsReqrequeteetape>> pvgListeReqrequeteEtape([FromBody] ObjetsWrapper<clsObjetEnvoiListe> data)
        {
            if (data?.Objets == null || data.Objets.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgListeReqrequeteEtape(data.Objets);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgListeReqrequeteEtapeResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
                //return Ok(new { Objets = result });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgListeReqrequeteEtape");
                return StatusCode(500, new { Erreur = ex.Message });
            }
        }

        //04/12/2026 jijo debut : confidentialite des consignes. Parametre CONSV = « N » : la consigne (AT_DESCRIPTION) d'une etape n'est lue que par son agent en charge, son attribueur,
        // les administrateurs et les observateurs du circuit. Modes Off / Observer ou appelant inconnu : pas de restriction.
        private void MasquerConsigne(clsReqrequeteetape e, Dictionary<string, HashSet<string>?> cache, string? codeRequete = null)
        {
            string code = string.IsNullOrEmpty(codeRequete) ? (e.RQ_CODEREQUETE ?? "") : codeRequete;
            if (_sessions.Mode != ModeAuth.Appliquer || code.Length == 0 || string.IsNullOrEmpty(e.AT_DESCRIPTION)) return;
            if (!cache.TryGetValue(code, out HashSet<string>? visibles))
            {
                visibles = AuthApi.Compte(HttpContext) is decimal cu
                    && decimal.TryParse(code, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out decimal rq)
                    ? _sessions.LignesConsigneVisibles(cu, rq) : null;
                cache[code] = visibles;
            }
            if (visibles != null && !visibles.Contains(e.AT_INDEXETAPE ?? "")) e.AT_DESCRIPTION = "";
        }
        //04/12/2026 jijo fin

        [HttpPost("pvgListeReqrequeteEtapeparRequete")]
        public ActionResult<List<clsReqrequeteetape>> pvgListeReqrequeteEtapeparRequete([FromBody] ObjetsWrapper<clsObjetEnvoiListe> data)
        {
            if (data?.Objets == null || data.Objets.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgListeReqrequeteEtapeparRequete(data.Objets);
                //04/12/2026 jijo debut : DEV-09, le contenu des etapes (consigne, observation, rapport) n'est rendu qu'aux administrateurs et aux operateurs intervenus sur la requete.
                // Les autres appelants (dont le client, qui lit seulement l'etat de l'etape) recoivent les memes lignes sans ces trois champs : aucun ecran n'est casse.
                // Modes Off / Observer : pas de restriction (comme AuthApi.Verifier).
                var contenuAutorise = new Dictionary<string, bool>();
                var consignesVisibles = new Dictionary<string, HashSet<string>?>(); //04/12/2026 jijo
                foreach (var e in result)
                {
                    if (string.IsNullOrEmpty(e.RQ_CODEREQUETE)) continue;
                    if (!contenuAutorise.TryGetValue(e.RQ_CODEREQUETE, out bool ok))
                    {
                        ok = _sessions.Mode != ModeAuth.Appliquer
                            || (decimal.TryParse(e.RQ_CODEREQUETE, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out decimal codeRq)
                                && AuthApi.Compte(HttpContext) is decimal cuAppelant && _sessions.PeutConsulterEtapes(cuAppelant, codeRq));
                        contenuAutorise[e.RQ_CODEREQUETE] = ok;
                    }
                    if (!ok) { e.AT_DESCRIPTION = ""; e.AT_OBSERVATION = ""; e.AT_NOMRAPPORT = ""; }
                    else MasquerConsigne(e, consignesVisibles); //04/12/2026 jijo : parametre « consignes visibles par tous » desactive
                }
                //04/12/2026 jijo fin
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgListeReqrequeteEtapeparRequeteResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
                //return Ok(new { Objets = result });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgListeReqrequeteEtapeparRequete");
                return StatusCode(500, new { Erreur = ex.Message });
            }
        }

        [HttpPost("pvgListeReqrequeteDoc")]
        public ActionResult<List<clsReqrequete>> pvgListeReqrequeteDoc([FromBody] ObjetsWrapper<clsObjetEnvoiListe> data)
        {
            if (data?.Objets == null || data.Objets.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgListeReqrequeteDoc(data.Objets);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgListeReqrequeteDocResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
                //return Ok(new { Objets = result });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgListeReqrequeteDoc");
                return StatusCode(500, new { Erreur = ex.Message });
            }
        }

        [HttpPost("pvgInfosDuClient")]
        public ActionResult<List<clsReqinfosduclient>> pvgInfosDuClient([FromBody] ObjetsWrapper<clsObjetEnvoiListe> data)
        {
            if (data?.Objets == null || data.Objets.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgInfosDuClient(data.Objets);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgInfosDuClientResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
                //return Ok(new { Objets = result });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgInfosDuClient");
                return StatusCode(500, new { Erreur = ex.Message });
            }
        }

        [HttpPost("pvgListeReqrequeteEtapeConsultation")]
        public ActionResult<List<clsReqrequeteetape>> pvgListeReqrequeteEtapeConsultation([FromBody] ObjetsWrapper<clsObjetEnvoiListe> data)
        {
            if (data?.Objets == null || data.Objets.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            //04/12/2026 jijo debut : DEV-01, controle d'acces cote serveur. Parametres attendus : agence puis code de la requete, tous deux numeriques
            // (la procedure PS_REQREQUETEETAPE les concatene dans du SQL dynamique : tout autre contenu est refuse).
            // Permis : administrateur local / reseau, ou operateur ayant (ou ayant eu) une etape sur la requete. Modes Off / Observer : jamais de refus (voir AuthApi.Verifier).
            foreach (var o in data.Objets)
            {
                string agence = o.OE_PARAM != null && o.OE_PARAM.Length > 0 ? (o.OE_PARAM[0] ?? "") : "";
                string codeReq = o.OE_PARAM != null && o.OE_PARAM.Length > 1 ? (o.OE_PARAM[1] ?? "") : "";
                bool agenceOk = agence.Length > 0 && agence.All(char.IsAsciiDigit);
                bool codeOk = codeReq.Length > 0 && codeReq.All(char.IsAsciiDigit);
                string? refusConsultation = null;
                if (!agenceOk || !codeOk)
                    refusConsultation = "Requête introuvable.";
                else
                {
                    decimal codeRequete = decimal.Parse(codeReq, System.Globalization.CultureInfo.InvariantCulture);
                    refusConsultation = AuthApi.Verifier(HttpContext, _sessions, "pvgListeReqrequeteEtapeConsultation", cu => _sessions.PeutConsulterEtapes(cu, codeRequete),
                        "Accès refusé : seuls les administrateurs et les opérateurs intervenus sur cette réclamation peuvent consulter ses étapes.");
                }
                if (refusConsultation != null)
                {
                    var refus = new List<clsReqrequeteetape> { new clsReqrequeteetape { clsResultat = new MgRequeteClients.DTO.BusinessObjects.clsResultat { SL_RESULTAT = "FALSE", SL_MESSAGE = refusConsultation, SL_CODEMESSAGE = "GNE0286" } } };
                    return Content(JsonConvert.SerializeObject(new { pvgListeReqrequeteEtapeConsultationResult = refus }, Formatting.Indented), "application/json");
                }
            }
            //04/12/2026 jijo fin

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgListeReqrequeteEtapeConsultation(data.Objets);
                //04/12/2026 jijo DEV-09 : ordre chronologique (la procedure PS_REQREQUETEETAPE n'a pas de ORDER BY) ; reponses d'erreur laissees telles quelles
                if (result.Count > 1 && result.All(x => x.clsResultat?.SL_RESULTAT == "TRUE"))
                    result = result.OrderBy(x => decimal.TryParse(x.AT_INDEXETAPE, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out decimal idx) ? idx : 0m).ToList();
                //04/12/2026 jijo debut : consignes reservees a leurs acteurs quand le parametre « consignes visibles par tous » est desactive
                var consignesVisiblesConsult = new Dictionary<string, HashSet<string>?>();
                string codeConsulte = data.Objets[0].OE_PARAM != null && data.Objets[0].OE_PARAM.Length > 1 ? (data.Objets[0].OE_PARAM[1] ?? "") : "";
                foreach (var x in result.Where(r => r.clsResultat?.SL_RESULTAT == "TRUE")) MasquerConsigne(x, consignesVisiblesConsult, codeConsulte);
                //04/12/2026 jijo fin
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgListeReqrequeteEtapeConsultationResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
                //return Ok(new { Objets = result });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgListeReqrequeteEtapeConsultation");
                return StatusCode(500, new { Erreur = ex.Message });
            }
        }

        [HttpPost("pvgChargerDansDataSetListeHistorique")]
        public ActionResult<List<clsReqrequete>> pvgChargerDansDataSetListeHistorique([FromBody] ObjetsWrapper<clsObjetEnvoiListe> data)
        {
            if (data?.Objets == null || data.Objets.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgChargerDansDataSetListeHistorique(data.Objets);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgChargerDansDataSetListeHistoriqueResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
                //return Ok(new { Objets = result });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgChargerDansDataSetListeHistorique");
                return StatusCode(500, new { Erreur = ex.Message });
            }
        }

        [HttpPost("pvgListeReqrequeteEtapeCombo")]
        public ActionResult<List<clsReqrequeteetape>> pvgListeReqrequeteEtapeCombo([FromBody] ObjetsWrapper<clsObjetEnvoiListe> data)
        {
            if (data?.Objets == null || data.Objets.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgListeReqrequeteEtapeCombo(data.Objets);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgListeReqrequeteEtapeComboResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
                //return Ok(new { Objets = result });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgListeReqrequeteEtapeCombo");
                return StatusCode(500, new { Erreur = ex.Message });
            }
        }


        //************************************************/


        [HttpPost("pvgMajReqrequeteEtapeParam")]
        public ActionResult<clsReqrequeteparetape> pvgMajReqrequeteEtapeParam([FromBody] ObjetsWrapper<clsReqrequeteparetape> data)
        {
            if (data?.Objets == null || data.Objets.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgMajReqrequeteEtapeParam(data.Objets);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgMajReqrequeteEtapeParamResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
                //return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgMajReqrequeteEtapeParam");
                return StatusCode(500, new { Erreur = ex.Message });
            }
        }

        [HttpPost("pvgListeReqrequeteEtapeParam")]
        public ActionResult<List<clsReqrequeteparetape>> pvgListeReqrequeteEtapeParam([FromBody] ObjetsWrapper<clsObjetEnvoiListe> data)
        {
            if (data?.Objets == null || data.Objets.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgListeReqrequeteEtapeParam(data.Objets);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgListeReqrequeteEtapeParamResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
                //return Ok(new { Objets = result });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgListeReqrequeteEtapeParam");
                return StatusCode(500, new { Erreur = ex.Message });
            }
        }

        [HttpPost("pvgListeReqrequeteEtapeParamCombo")]
        public ActionResult<List<clsReqrequeteparetape>> pvgListeReqrequeteEtapeParamCombo([FromBody] ObjetsWrapper<clsObjetEnvoiListe> data)
        {
            if (data?.Objets == null || data.Objets.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgListeReqrequeteEtapeParamCombo(data.Objets);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgListeReqrequeteEtapeParamComboResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
                //return Ok(new { Objets = result });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgListeReqrequeteEtapeParamCombo");
                return StatusCode(500, new { Erreur = ex.Message });
            }
        }

        [HttpPost("pvgForgotPassword")]
        public ActionResult<List<clsReqmotdepasseoublier>> pvgForgotPassword([FromBody] ObjetsWrapper<clsReqmotdepasseoublier> data)
        {
            if (data?.Objets == null || data.Objets.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgForgotPassword(data.Objets);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgForgotPasswordResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
                //return Ok(new { Objets = result });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgForgotPassword");
                return StatusCode(500, new { Erreur = ex.Message });
            }
        }

        [HttpPost("pvgPasswordRequest")]
        public ActionResult<List<clsReqcompteutilisateur>> pvgPasswordRequest([FromBody] ObjetsWrapper<clsReqcompteutilisateur> data)
        {
            if (data?.Objets == null || data.Objets.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            try
            {
                // DEV-12 : le mot de passe n'est plus jamais renvoye ; on envoie un lien a usage unique (e-mail ou SMS)
                var service = new ReinitialisationMotDePasseService(_configuration, _logger);
                var demande = data.Objets[0];
                var resultat = service.Demander(demande.CU_CONTACT, demande.CU_LOGIN);
                var result = new List<clsReqcompteutilisateur> { new clsReqcompteutilisateur { clsResultat = resultat } };
                var json = JsonConvert.SerializeObject(new { pvgPasswordRequestResult = result }, Formatting.Indented);

                return Content(json, "application/json");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgPasswordRequest");
                return StatusCode(500, new { Erreur = ex.Message });
            }
        }

        [HttpPost("pvgListeSMS")]
        public ActionResult<List<clsReqsmsout>> pvgListeSMS([FromBody] ObjetsWrapper<clsObjetEnvoiListe> data)
        {
            if (data?.Objets == null || data.Objets.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgListeSMS(data.Objets);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgListeSMSResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
                //return Ok(new { Objets = result });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgListeSMS");
                return StatusCode(500, new { Erreur = ex.Message });
            }
        }

        [HttpPost("pvgLectureNotification")]
        public ActionResult<List<clsReqsmsout>> pvgLectureNotification([FromBody] ObjetsWrapper<clsObjetEnvoiListe> data)
        {
            if (data?.Objets == null || data.Objets.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgLectureNotification(data.Objets);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgLectureNotificationResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
                //return Ok(new { Objets = result });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgLectureNotification");
                return StatusCode(500, new { Erreur = ex.Message });
            }
        }

        [HttpPost("pvgListeReqrequeteBCAO")]
        public ActionResult<List<clsEditionEtatReclamation>> pvgListeReqrequeteBCAO([FromBody] ObjetsWrapper<clsObjetEnvoiListe> data)
        {
            if (data?.Objets == null || data.Objets.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgListeReqrequeteBCAO(data.Objets);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgListeReqrequeteBCAOResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
                //return Ok(new { Objets = result });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgListeReqrequeteBCAO");
                return StatusCode(500, new { Erreur = ex.Message });
            }
        }

        [HttpPost("pvgMajReqrequeteContentieux")]
        public ActionResult<List<clsRequetecontentieux>> pvgMajReqrequeteContentieux([FromBody] ObjetsWrapper<clsRequetecontentieux> data)
        {
            if (data?.Objets == null || data.Objets.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgMajReqrequeteContentieux(data.Objets);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgMajReqrequeteContentieuxResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
                //return Ok(new { Objets = result });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgMajReqrequeteContentieux");
                return StatusCode(500, new { Erreur = ex.Message });
            }
        }

        [HttpPost("pvgListeReqrequeteContentieux")]
        public ActionResult<List<clsRequetecontentieux>> pvgListeReqrequeteContentieux([FromBody] ObjetsWrapper<clsObjetEnvoiListe> data)
        {
            if (data?.Objets == null || data.Objets.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgListeReqrequeteContentieux(data.Objets);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgListeReqrequeteContentieuxResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
                //return Ok(new { Objets = result });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgListeReqrequeteContentieux");
                return StatusCode(500, new { Erreur = ex.Message });
            }
        }

        [HttpPost("pvgListeReqrequeteContentieuxCombo")]
        public ActionResult<List<clsRequetecontentieux>> pvgListeReqrequeteContentieuxCombo([FromBody] ObjetsWrapper<clsObjetEnvoiListe> data)
        {
            if (data?.Objets == null || data.Objets.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgListeReqrequeteContentieuxCombo(data.Objets);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgListeReqrequeteContentieuxComboResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
                //return Ok(new { Objets = result });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgListeReqrequeteContentieuxCombo");
                return StatusCode(500, new { Erreur = ex.Message });
            }
        }


        //[HttpPost("pvgMajReqrequeteContentieuxUPloadFile")]
        //public ActionResult<clsRequetecontentieux> pvgMajReqrequeteContentieuxUPloadFile()
        //{
        //    try
        //    {
        //        var service = new RequeteClientsClasse(_configuration);
        //        var result = service.pvgMajReqrequeteContentieuxUPloadFile();
        //        return Ok(result);
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError(ex, "Erreur dans pvgMajReqrequeteContentieuxUPloadFile");
        //        return StatusCode(500, new { Erreur = ex.Message });
        //    }
        //}

        // [HttpPost("pvgpvgMajReqrequeteEtapeUPloadFile")]
        //public ActionResult<clsReqrequeteetape> pvgpvgMajReqrequeteEtapeUPloadFile()
        //{
        //    try
        //    {
        //        var service = new RequeteClientsClasse(_configuration);
        //        var result = service.pvgpvgMajReqrequeteEtapeUPloadFile();
        //        return Ok(result);
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError(ex, "Erreur dans pvgpvgMajReqrequeteEtapeUPloadFile");
        //        return StatusCode(500, new { Erreur = ex.Message });
        //    }
        //}

        //[HttpPost("pvgpvgMajReqrequeteUPloadFile")]
        //public ActionResult<clsReqrequete> pvgpvgMajReqrequeteUPloadFile()
        //{
        //    try
        //    {
        //        var service = new RequeteClientsClasse(_configuration);
        //        var result = service.pvgpvgMajReqrequeteUPloadFile();
        //        return Ok(result);
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError(ex, "Erreur dans pvgpvgMajReqrequeteUPloadFile");
        //        return StatusCode(500, new { Erreur = ex.Message });
        //    }
        //}

        [HttpPost("pvgNomDeLaStructure")]
        public ActionResult<string> pvgNomDeLaStructure([FromBody] clsParametreglobale request)
        {
            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgNomDeLaStructure(request.PP_CODEPARAMETRE);
                // Sérialiser avec Newtonsoft
                var json =  JsonConvert.SerializeObject(result, Formatting.Indented);

                var jObject = JObject.Parse(result);

                // Vérifie si la propriété "Table" existe, puis la renomme en "TABLE"
                if (jObject["Table"] != null)
                {
                    jObject["TABLE"] = jObject["Table"];
                    jObject.Remove("Table");
                }

                // Re-stringify (équivalent de JSON.stringify)
                string jsonModifie = JsonConvert.SerializeObject(jObject.ToString());

                return jsonModifie;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgNomDeLaStructure");
                return StatusCode(500, new { Erreur = ex.Message });
            }
        }

        //[HttpPost("pvgNomDeLaStructure")]
        //public ActionResult<string> pvgNomDeLaStructure([FromQuery] string PP_CODEPARAMETRE)
        //{
        //    try
        //    {
        //        var service = new RequeteClientsClasse(_configuration);
        //        var result = service.pvgNomDeLaStructure(PP_CODEPARAMETRE);
        //        return Ok(result);
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError(ex, "Erreur dans pvgNomDeLaStructure");
        //        return StatusCode(500, new { Erreur = ex.Message });
        //    }
        //}

        [HttpPost("pvgTableauDeBord")]
        public ActionResult<clsTableauDeBord> pvgTableauDeBord([FromBody] clsParametreglobale request)
        {
            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgTableauDeBord(request.AG_CODEAGENCE, request.RQ_DATEDEBUT, request.RQ_DATEFIN, request.CU_CODECOMPTEUTULISATEUR, request.TYPEETAT);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgTableauDeBordResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");

                //return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgTableauDeBord");
                return StatusCode(500, new { Erreur = ex.Message });
            }
        }

        [HttpPost("pvgMajUtilisateurDroitParam")]
        public ActionResult<List<clsRequtilisateurdroitparametre>> pvgMajUtilisateurDroitParam([FromBody] ObjetsWrapper<clsRequtilisateurdroitparametre> data)
        {
            if (data?.Objets == null || data.Objets.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgMajUtilisateurDroitParam(data.Objets);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgMajUtilisateurDroitParamResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
                //return Ok(new { Objets = result });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgMajUtilisateurDroitParam");
                return StatusCode(500, new { Erreur = ex.Message });
            }
        }

        [HttpPost("pvgListeUtilisateurDroitParam")]
        public ActionResult<List<clsRequtilisateurdroitparametre>> pvgListeUtilisateurDroitParam([FromBody] ObjetsWrapper<clsObjetEnvoiListe> data)
        {
            if (data?.Objets == null || data.Objets.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgListeUtilisateurDroitParam(data.Objets);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgMajUtilisateurDroitParamResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
                //return Ok(new { Objets = result });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgListeUtilisateurDroitParam");
                return StatusCode(500, new { Erreur = ex.Message });
            }
        }


        [HttpPost("pvgListeUtilisateurDroitParamCombo")]
        public ActionResult<List<clsRequtilisateurdroitparametre>> pvgListeUtilisateurDroitParamCombo([FromBody] ObjetsWrapper<clsObjetEnvoiListe> data)
        {
            if (data?.Objets == null || data.Objets.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgListeUtilisateurDroitParamCombo(data.Objets);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgMajUtilisateurDroitParamResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
                //return Ok(new { Objets = result });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgListeUtilisateurDroitParamCombo");
                return StatusCode(500, new { Erreur = ex.Message });
            }
        }

        [HttpPost("pvgMajUtilisateurDroit")]
        public ActionResult<List<clsRequtilisateurdroit>> pvgMajUtilisateurDroit([FromBody] ObjetsWrapper<clsRequtilisateurdroit> data)
        {
            if (data?.Objets == null || data.Objets.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgMajUtilisateurDroit(data.Objets);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgMajUtilisateurDroitResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
                //return Ok(new { Objets = result });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgMajUtilisateurDroit");
                return StatusCode(500, new { Erreur = ex.Message });
            }
        }


        [HttpPost("pvgListeUtilisateurDroit")]
        public ActionResult<List<clsRequtilisateurdroit>> pvgListeUtilisateurDroit([FromBody] ObjetsWrapper<clsObjetEnvoiListe> data)
        {
            if (data?.Objets == null || data.Objets.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgListeUtilisateurDroit(data.Objets);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgListeUtilisateurDroitResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
                //return Ok(new { Objets = result });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgListeUtilisateurDroit");
                return StatusCode(500, new { Erreur = ex.Message });
            }
        }

        [HttpPost("pvgListeUtilisateurDroitCombo")]
        public ActionResult<List<clsRequtilisateurdroit>> pvgListeUtilisateurDroitCombo([FromBody] ObjetsWrapper<clsObjetEnvoiListe> data)
        {
            if (data?.Objets == null || data.Objets.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgListeUtilisateurDroitCombo(data.Objets);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgListeUtilisateurDroitComboResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
                //return Ok(new { Objets = result });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgListeUtilisateurDroitCombo");
                return StatusCode(500, new { Erreur = ex.Message });
            }
        }

        [HttpPost("pvgListeUtilisateurDroitInfo")]
        public ActionResult<List<clsRequtilisateurdroit>> pvgListeUtilisateurDroitInfo([FromBody] ObjetsWrapper<clsObjetEnvoiListe> data)
        {
            if (data?.Objets == null || data.Objets.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgListeUtilisateurDroitInfo(data.Objets);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgListeUtilisateurDroitInfoResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
                //return Ok(new { Objets = result });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgListeUtilisateurDroitInfo");
                return StatusCode(500, new { Erreur = ex.Message });
            }
        }


        [HttpPost("pvgInsertIntoDatasetZoneWeb")]
        public ActionResult<clsZoneDTO> pvgInsertIntoDatasetZoneWeb()
        {
            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgInsertIntoDatasetZoneWeb();
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(result);

                return Content(json, "application/json");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgInsertIntoDatasetZoneWeb");
                return StatusCode(500, new { Erreur = ex.Message });
            }
        }

        [HttpPost("pvgInsertIntoDatasetAgenceWeb")]
        public ActionResult<clsAgenceDTO> pvgInsertIntoDatasetAgenceWeb([FromBody] clsParametreglobale request)
        {
            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgInsertIntoDatasetAgenceWeb(request.EX_EXERCICE, request.SO_CODESOCIETE, request.OP_CODEOPERATEUR, request.ZN_CODEZONE);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(result);

                return Content(json, "application/json");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgInsertIntoDatasetAgenceWeb");
                return StatusCode(500, new { Erreur = ex.Message });
            }
        }


        [HttpPost("pvgInsertIntoDatasetExerciceWeb")]
        public ActionResult<clsExerciceDTO> pvgInsertIntoDatasetExerciceWeb()
        {
            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgInsertIntoDatasetExerciceWeb();
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(result);

                return Content(json, "application/json");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgInsertIntoDatasetExerciceWeb");
                return StatusCode(500, new { Erreur = ex.Message });
            }
        }

        [HttpPost("pvgInsertIntoDatasetPeriodiciteWeb")]
        public ActionResult<clsPeriodiciteDTO> pvgInsertIntoDatasetPeriodiciteWeb()
        {
            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgInsertIntoDatasetPeriodiciteWeb();
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(result);

                return Content(json, "application/json");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgInsertIntoDatasetPeriodiciteWeb");
                return StatusCode(500, new { Erreur = ex.Message });
            }
        }

       

        [HttpPost("pvgInsertIntoDatasetListeClient")]
        public ActionResult<List<clsReqcompteutilisateur>> pvgInsertIntoDatasetListeClient([FromBody] ObjetsWrapper<clsObjetEnvoiListe> data)
        {
            if (data?.Objets == null || data.Objets.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgInsertIntoDatasetListeClient(data.Objets);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(result);

                return Content(json, "application/json");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgInsertIntoDatasetListeClient");
                return StatusCode(500, new { Erreur = ex.Message });
            }
        }


        [HttpPost("pvgPeriodiciteWeb")]
        public ActionResult<clsPeriodeDTO> pvgPeriodiciteWeb([FromBody] clsParametreglobale request)
        {
            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgPeriodiciteWeb(request.PE_CODEPERIODICITE);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(result);

                return Content(json, "application/json");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgPeriodiciteWeb");
                return StatusCode(500, new { Erreur = ex.Message });
            }
        }

        [HttpPost("pvgPeriodiciteDateDebutFin")]
        public ActionResult<clsPeriodeDateDebutDateFinDTO> pvgPeriodiciteDateDebutFin([FromBody] clsParametreglobale request)
        {
            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgPeriodiciteDateDebutFin(request.EX_EXERCICE, request.MO_CODEMOIS, request.PE_CODEPERIODICITE);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(result);

                return Content(json, "application/json");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgPeriodiciteDateDebutFin");
                return StatusCode(500, new { Erreur = ex.Message });
            }
        }

        [HttpPost("pvgFrequenceReclamation")]
        public ActionResult<clsFrequenceReclamationDTO> pvgFrequenceReclamation([FromBody] clsParametreglobale request)
        {
            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgFrequenceReclamation( request.AG_CODEAGENCE,request.RQ_DATEDEBUT,  request.RQ_DATEFIN,  request.CU_CODECOMPTEUTULISATEUR,  request.TYPEETAT);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgFrequenceReclamationResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result);

                return Content(json, "application/json");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgFrequenceReclamation");
                return StatusCode(500, new { Erreur = ex.Message });
            }
        }

        [HttpPost("pvgChargerDansDataSetDASHBOARD")]
        public ActionResult<List<clsReqrequete>> pvgChargerDansDataSetDASHBOARD([FromBody] ObjetsWrapper<clsObjetEnvoiListe> data)
        {
            if (data?.Objets == null || data.Objets.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgChargerDansDataSetDASHBOARD(data.Objets);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgChargerDansDataSetDASHBOARDResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgChargerDansDataSetDASHBOARD");
                return StatusCode(500, new { Erreur = ex.Message });
            }
        }

        [HttpPost("pvgTableauDeBordstatistique")]
        public ActionResult<clsTableauDeBord> pvgTableauDeBordstatistique([FromBody] clsParametreglobale request)
        {
            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgTableauDeBordstatistique(request.AG_CODEAGENCE,  request.RQ_DATEDEBUT,  request.RQ_DATEFIN,  request.CU_CODECOMPTEUTULISATEUR,  request.TYPEETAT);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgTableauDeBordstatistiqueResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgTableauDeBordstatistique");
                return StatusCode(500, new { Erreur = ex.Message });
            }
        }

        [HttpPost("pvgMajReqrequeteAvisclient")]
        public ActionResult<List<clsReqrequete>> pvgMajReqrequeteAvisclient([FromBody] ObjetsWrapper<clsReqrequete> data)
        {
            if (data?.Objets == null || data.Objets.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgMajReqrequeteAvisclient(data.Objets);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgMajReqrequeteAvisclientResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgMajReqrequeteAvisclient");
                return StatusCode(500, new { Erreur = ex.Message });
            }
        }

        [HttpPost("pvgAjouterdroitOperateur")]
        public ActionResult<string> pvgAjouterdroitOperateur([FromBody] RequtilisateurdroitparametreWrapper data)
        {
            if (data?.Objet == null || data.Objet.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            //03/12/2026 jijo debut
            // DEV-11 (limite 1) : attribuer des droits exige le droit 7 « creation d'un operateur » (verifie cote serveur)
            string? refusDroit = AuthApi.Verifier(HttpContext, _sessions, "pvgAjouterdroitOperateur", cu => _sessions.PossedeDroit(cu, 7),
                "Accès refusé : vous n'avez pas le droit « création d'un opérateur », nécessaire pour attribuer des droits.");
            if (refusDroit != null) return AuthApi.RefusTable(refusDroit);
            //03/12/2026 jijo fin

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgAjouterdroitOperateur(data.Objet);
                var jObject = JObject.Parse(result);

                // Vérifie si la propriété "Table" existe, puis la renomme en "TABLE"
                if (jObject["Table"] != null)
                {
                    jObject["TABLE"] = jObject["Table"];
                    jObject.Remove("Table");
                }

                // Re-stringify (équivalent de JSON.stringify)
                string jsonModifie = JsonConvert.SerializeObject(jObject.ToString());

                return jsonModifie;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgAjouterdroitOperateur");
                return StatusCode(500, new { Erreur = ex.Message });
            }
        }

        [HttpPost("pvgDroitParOperateurs")]
        public ActionResult<List<clsRequtilisateurdroitparametre>> pvgDroitParOperateurs([FromBody] ObjetsWrapper<clsRequtilisateurdroitparametre> data)
        {
            if (data?.Objets == null || data.Objets.Count == 0)
                return BadRequest("Paramètre Objets manquant ou vide.");

            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgDroitParOperateurs(data.Objets);
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(new { pvgDroitParOperateursResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                return Content(json, "application/json");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgDroitParOperateurs");
                return StatusCode(500, new { Erreur = ex.Message });
            }
        }

        [HttpPost("pvgInsertIntoDatasetListeDroitUtilisateur")]
        public ActionResult<List<clsRequtilisateurdroitparametre>> pvgInsertIntoDatasetListeDroitUtilisateur()
        {
            try
            {
                var service = new RequeteClientsClasse(_configuration);
                var result = service.pvgInsertIntoDatasetListeDroitUtilisateur();
                // Sérialiser avec Newtonsoft
                var json = JsonConvert.SerializeObject(result);

                return Content(json, "application/json");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans pvgInsertIntoDatasetListeDroitUtilisateur");
                return StatusCode(500, new { Erreur = ex.Message });
            }
        }


        //***********************UPLOAD FILE ***************************************//
        [HttpPost("pvgpvgMajReqrequeteEtapeUPloadFile")]
        public async Task<IActionResult> UploadEtape()
        {
            return await TraiterFichiersAsync("pvgMajReqrequeteEtapeUPloadFile");
        }

        [HttpPost("pvgpvgMajReqrequeteUPloadFile")]
        public async Task<IActionResult> UploadRequete()
        {
            return await TraiterFichiersAsync("pvgMajReqrequeteUPloadFile");
        }

        [HttpPost("pvgMajReqrequeteContentieuxUPloadFile")]
        public async Task<IActionResult> UploadContentieux()
        {
            return await TraiterFichiersAsync("pvgMajReqrequeteContentieuxUPloadFile");
        }

        private async Task<IActionResult> TraiterFichiersAsync(string action)
        {
            try
            {
                var fichiers = Request.Form.Files;
                var cheminDossier = Path.Combine(_env.WebRootPath ?? _env.ContentRootPath, "FICHIERS");

                if (!Directory.Exists(cheminDossier))
                    Directory.CreateDirectory(cheminDossier);

                var nomsFichiers = new List<string>();

                foreach (var fichier in fichiers)
                {
                    var nomFichier = Path.GetFileName(fichier.FileName).Replace(" ", "");
                    var cheminFichier = Path.Combine(cheminDossier, nomFichier);

                    using (var stream = new FileStream(cheminFichier, FileMode.Create))
                    {
                        await fichier.CopyToAsync(stream);
                    }

                    nomsFichiers.Add(nomFichier);
                }

                // Extraire les données du formulaire
                var form = Request.Form;

                switch (action)
                {
                    case "pvgMajReqrequeteEtapeUPloadFile":
                        clsDeclaration.DOCS_FICHIERS = nomsFichiers.ToArray();
                        clsDeclaration.AG_CODEAGENCE = form["AG_CODEAGENCE"];
                        clsDeclaration.RQ_CODEREQUETE = form["RQ_CODEREQUETE"];
                        clsDeclaration.AT_INDEXETAPE = form["AT_INDEXETAPE"];
                        clsDeclaration.RE_CODEETAPE = form["RE_CODEETAPE"];
                        clsDeclaration.AT_DATEFINTRAITEMENTETAPE = form["AT_DATEFINTRAITEMENTETAPE"];
                        clsDeclaration.AT_OBSERVATION = form["AT_OBSERVATION"];
                        //pvgpvgMajReqrequeteEtapeUPloadFile();
                        try
                        {
                            var service = new RequeteClientsClasse(_configuration);
                            var result = service.pvgpvgMajReqrequeteEtapeUPloadFile();
                            // Sérialiser avec Newtonsoft
                            var json = JsonConvert.SerializeObject(new { pvgpvgMajReqrequeteEtapeUPloadFileResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                            return Content(json, "application/json");
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "Erreur dans pvgpvgMajReqrequeteEtapeUPloadFile");
                            return StatusCode(500, new { Erreur = ex.Message });
                        }
                        //break;

                    case "pvgMajReqrequeteUPloadFile":
                        clsDeclaration.DOCS_FICHIERS = nomsFichiers.ToArray();
                        clsDeclaration.RQ_CODEREQUETE = form["RQ_CODEREQUETE"];
                        //pvgpvgMajReqrequeteUPloadFile();
                        try
                        {
                            var service = new RequeteClientsClasse(_configuration);
                            var result = service.pvgpvgMajReqrequeteUPloadFile();
                            // Sérialiser avec Newtonsoft
                            var json = JsonConvert.SerializeObject(new { pvgpvgMajReqrequeteUPloadFileResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                            return Content(json, "application/json");
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "Erreur dans pvgpvgMajReqrequeteUPloadFile");
                            return StatusCode(500, new { Erreur = ex.Message });
                        }
                        //break;

                    case "pvgMajReqrequeteContentieuxUPloadFile":
                        clsDeclaration.DOCS_FICHIERS = nomsFichiers.ToArray();
                        clsDeclaration.CT_CODEREQUETECONTENTIEUX = form["CT_CODEREQUETECONTENTIEUX"];
                        //pvgMajReqrequeteContentieuxUPloadFile();
                        try
                        {
                            var service = new RequeteClientsClasse(_configuration);
                            var result = service.pvgMajReqrequeteContentieuxUPloadFile();
                            // Sérialiser avec Newtonsoft
                            var json = JsonConvert.SerializeObject(new { pvgMajReqrequeteContentieuxUPloadFileResult = result }, Formatting.Indented); //JsonConvert.SerializeObject(result, Formatting.Indented);

                            return Content(json, "application/json");
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "Erreur dans pvgMajReqrequeteContentieuxUPloadFile");
                            return StatusCode(500, new { Erreur = ex.Message });
                        }
                       // break;
                }

                return Ok(new { Message = "Fichiers enregistrés avec succès", Fichiers = nomsFichiers });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Erreur = ex.Message });
            }
        }
        //*************************************************************************//







    }
    }
