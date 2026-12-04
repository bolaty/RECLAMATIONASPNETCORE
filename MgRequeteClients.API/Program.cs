using Microsoft.Extensions.Configuration;
using MgRequeteClients.DAL;
using Microsoft.Extensions.DependencyInjection;
using MgRequeteClients.Tools.Classes;
using MgRequeteClients.API.Configuration;
using MgRequeteClients.API.Services;
using MgRequeteClients.API.Service;
using MgRequeteClients.API.ServiceContract;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi.Models;
using Microsoft.Extensions.FileProviders;


Environment.SetEnvironmentVariable("DOTNET_ENVIRONMENT", "Development");

var builder = WebApplication.CreateBuilder(args); //pour docker

// DEV-10 : activation du journal log4net (Logs/mg-requeteclients.log). Avant, log4net n'etait pas configure : rien n'etait ecrit.
log4net.Config.XmlConfigurator.Configure(log4net.LogManager.GetRepository(System.Reflection.Assembly.GetEntryAssembly()!), new FileInfo(Path.Combine(AppContext.BaseDirectory, "log4net.config")));
log4net.LogManager.GetLogger("Demarrage").Info("API RECLAMATION version " + MgRequeteClients.API.Controller.VersionApplication.Numero + " (compilee le " + MgRequeteClients.API.Controller.VersionApplication.DateCompilation + ")."); //04/12/2026 jijo : version dans le journal au demarrage

// 1. Charger la configuration
var configuration = builder.Configuration;

////pour docker
//builder.Configuration
//    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
//    .AddEnvironmentVariables();
////pour docker
///

//pour docker
// 1. Charger D'ABORD le JSON, PUIS les variables d'environnement
builder.Configuration
    .AddJsonFile("appsettings.json", optional: false)
    .AddEnvironmentVariables(); // Les variables écrasent le JSON

// Après avoir chargé la configuration:
var connectionString = builder.Configuration["ConnectionStrings:DefaultConnection"]
    .Replace("__DEFAULT_CONNECTION__",
        Environment.GetEnvironmentVariable("DEFAULT_CONNECTION") ?? string.Empty);

builder.Configuration["ConnectionStrings:DefaultConnection"] = connectionString;

// 2. Remplacer les variables pour ApiEndpoints
var apiEndpoints = builder.Configuration.GetSection("ApiEndpoints");
foreach (var endpoint in apiEndpoints.GetChildren())
{
    var value = endpoint.Value;
    if (!string.IsNullOrEmpty(value) && value.Contains("__"))
    {
        var envVarName = value.Trim('_');
        var envVarValue = Environment.GetEnvironmentVariable(envVarName) ?? string.Empty;
        builder.Configuration[$"ApiEndpoints:{endpoint.Key}"] = value.Replace($"__{envVarName}__", envVarValue);
    }
}


// 2. Ajouter les services
builder.Services.AddControllers(); //  Nécessaire pour détecter les contrôleurs
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// 3. Configuration custom
builder.Services.Configure<ApiEndpointsOptions>(
    builder.Configuration.GetSection("ApiEndpoints"));

builder.Services.AddScoped<ClientDAO>();
builder.Services.AddTransient<SmsService>();
clsDeclaration.InitialiserConfiguration(builder.Configuration);
builder.Services.AddScoped<IwsAgence, wsAgence>();
builder.Services.AddScoped<IRequeteClientsClasse, RequeteClientsClasse>();
//03/12/2026 jijo
builder.Services.AddHostedService<RelanceAutomatiqueService>(); // DEV-07 : relances automatiques des etapes en retard (desactivees par defaut, reglage dans Parametres)
builder.Services.AddSingleton<SessionApiService>(); // DEV-11 (limite 1) : sessions de l'API (jeton a la connexion, table REQSESSIONAPI)
//03/12/2026 jijo

// Ajout du service CORS global
builder.Services.AddCors(options =>
{
    options.AddPolicy("PolitiqueCORSLibre", policy =>
    {
        //03/12/2026 jijo debut
        // DEV-11 (limite 1) : si Auth:OriginesAutorisees est renseigne (liste, ou texte separe par des virgules), seules ces adresses du front
        // peuvent appeler l'API depuis un navigateur ; vide = toutes les origines, comme avant.
        var originesAutorisees = builder.Configuration.GetSection("Auth:OriginesAutorisees").GetChildren()
            .Select(c => c.Value).Where(v => !string.IsNullOrWhiteSpace(v)).Select(v => v!.Trim().TrimEnd('/')).ToList();
        string? originesBrutes = builder.Configuration["Auth:OriginesAutorisees"];
        if (originesAutorisees.Count == 0 && !string.IsNullOrWhiteSpace(originesBrutes))
            originesAutorisees = originesBrutes.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(v => v.TrimEnd('/')).ToList();
        if (originesAutorisees.Count > 0)
            policy.WithOrigins(originesAutorisees.ToArray()).AllowAnyHeader().AllowAnyMethod();
        else
        //03/12/2026 jijo fin
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();
app.UseStaticFiles(); // Pour wwwroot

// Pour ton dossier personnalisé
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(
        Path.Combine(Directory.GetCurrentDirectory(), "FICHIERS")),
    RequestPath = "/FICHIERS"
});
// 4. Middleware
if (app.Environment.IsDevelopment())
{
    try
    {
        app.UseSwagger();
        app.UseSwaggerUI(); 
    }
    catch (Exception ex)
    {
        Console.WriteLine("Swagger config failed: " + ex.Message);
    }
   
}

// Activation de CORS avant les contrôleurs
app.UseCors("PolitiqueCORSLibre");
//03/12/2026 jijo
app.UseMiddleware<AuthApiMiddleware>(); // DEV-11 (limite 1) : jeton de session exige sur les routes de l'API (hors connexion), voir Auth:Mode
//03/12/2026 jijo

app.UseHttpsRedirection();
app.UseStaticFiles(); // pour accéder aux fichiers statiques
// 5. Ajouter le mappage des contrôleurs
app.UseAuthorization();
app.MapControllers(); //  Obligatoire pour que les endpoints soient reconnus

app.Run();
