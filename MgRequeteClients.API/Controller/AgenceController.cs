using Microsoft.AspNetCore.Mvc;
using MgRequeteClients.API.Service;
using System.Data;
using Microsoft.Data.SqlClient;
using System.IO;

// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace MgRequeteClients.API.Controller
{
    [Route("Agence.svc/")]
    
    public class AgenceController : ControllerBase
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<AgenceController> _logger;
        private readonly string connectionString = "Server=162.19.152.91;Database=dbMgRequeteClientsTestGesci;User Id=Python;Password=PYTh@n2024#;";
        //Server=162.19.152.91,1433;Database=dbMgRequeteClientsTestGesci;User Id = Python; Password=PYTh @n2024#;
        public AgenceController(IConfiguration configuration, ILogger<AgenceController> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        [HttpGet("test")]
        public IActionResult Test()
        {
            return Ok("Test réussi");
        }
       

        [HttpGet("clients")]
        public ActionResult<DataSet> GetClients()
        {
            DataSet dataSet = new DataSet();

            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    string query = "SELECT CU_CODECOMPTEUTULISATEUR FROM REQCOMPTEUTILISATEUR ";

                    using (SqlDataAdapter adapter = new SqlDataAdapter(query, connection))
                    {
                        adapter.Fill(dataSet, "Clients");
                    }
                }

                return Ok("il fonctionne");
            }
            catch (Exception ex)
            {
                return BadRequest($"Erreur : {ex.Message}");
            }
        }


        [HttpPost("ajouter")]
        public IActionResult AjouterAgence([FromBody] MgRequeteClients.DTO.BusinessObjects.clsAgence agence)
        {
            _logger.LogInformation("Endpoint appelé");
            var service = new wsAgence(_configuration);
            var result = service.AjouterAgence(agence);
            return Ok(result);
        }

        // GET: api/<AgenceController>
        [HttpGet]
        public IEnumerable<string> Get()
        {
            return new string[] { "value1", "value2" };
        }

        // GET api/<AgenceController>/5
        [HttpGet("{id}")]
        public string Get(int id)
        {
            return "value";
        }

        // POST api/<AgenceController>
        [HttpPost]
        public void Post([FromBody] string value)
        {
        }

        // PUT api/<AgenceController>/5
        [HttpPut("{id}")]
        public void Put(int id, [FromBody] string value)
        {
        }

        // DELETE api/<AgenceController>/5
        [HttpDelete("{id}")]
        public void Delete(int id)
        {
        }
    }
}
