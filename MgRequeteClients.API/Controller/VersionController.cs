using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using System.Globalization;
using System.Reflection;

namespace MgRequeteClients.API.Controller
{
    /// <summary>
    /// Version de l'API : numero SemVer defini dans Directory.Build.props (propriete Version), date de compilation de l'assembly.
    /// </summary>
    public static class VersionApplication
    {
        public static string Numero { get; } = LireNumero();

        /// <summary>Date de compilation (jj/mm/aaaa hh:mm), d'apres la date du fichier de l'assembly.</summary>
        public static string DateCompilation { get; } = LireDate();

        private static string LireNumero()
        {
            Assembly a = typeof(VersionApplication).Assembly;
            string? v = a.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? a.GetName().Version?.ToString(3);
            if (string.IsNullOrWhiteSpace(v)) return "inconnue";
            int plus = v.IndexOf('+'); // suffixe « +<commit> » eventuel ajoute par le SDK
            return plus >= 0 ? v.Substring(0, plus) : v;
        }

        private static string LireDate()
        {
            try
            {
                string chemin = typeof(VersionApplication).Assembly.Location;
                return string.IsNullOrEmpty(chemin) ? "" : File.GetLastWriteTime(chemin).ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
            }
            catch
            {
                return "";
            }
        }
    }

    /// <summary>Endpoint public (sans session) : la page de connexion affiche la version avant toute authentification. Meme convention que les autres : reponse {pvgVersionResult:[{...}]}.</summary>
    [Route("RequeteClientsClasse.svc/")]
    public class VersionController : ControllerBase
    {
        private readonly IWebHostEnvironment _env;

        public VersionController(IWebHostEnvironment env)
        {
            _env = env;
        }

        [HttpPost("pvgVersion")]
        public IActionResult pvgVersion()
        {
            var rep = new Dictionary<string, object>
            {
                {
                    "pvgVersionResult",
                    new[]
                    {
                        new Dictionary<string, string>
                        {
                            { "VERSION", VersionApplication.Numero },
                            { "DATE_COMPILATION", VersionApplication.DateCompilation },
                            { "ENVIRONNEMENT", _env.EnvironmentName }
                        }
                    }
                }
            };
            return new ContentResult { Content = JsonConvert.SerializeObject(rep, Formatting.Indented), ContentType = "application/json" };
        }
    }
}
