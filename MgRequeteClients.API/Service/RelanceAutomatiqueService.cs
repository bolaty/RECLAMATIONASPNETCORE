using System.Reflection;
using log4net;
using MgRequeteClients.Tools.Classes;

namespace MgRequeteClients.API.Service
{
    /// <summary>
    /// DEV-07 : tache de fond qui relance par e-mail les etapes en retard (agent + administrateurs).
    /// Reglages dans l'ecran Parametres : activation (desactivee par defaut), jours de grace, frequence, heure d'envoi.
    /// Une etape n'est jamais relancee plus d'une fois par periode de frequence (table REQRELANCEAUTO), meme apres un redemarrage de l'API.
    /// </summary>
    public class RelanceAutomatiqueService : BackgroundService
    {
        private static readonly ILog Log = LogManager.GetLogger(MethodBase.GetCurrentMethod()!.DeclaringType);

        /// <summary>Periode de verification (l'heure d'envoi reglee dans Parametres est respectee a cette precision pres).</summary>
        private static readonly TimeSpan PERIODE = TimeSpan.FromMinutes(10);
        private static readonly TimeSpan PREMIER_DELAI = TimeSpan.FromSeconds(30);

        private readonly IConfiguration _configuration;
        private DateTime _dernierJourExecute = DateTime.MinValue;

        public RelanceAutomatiqueService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        protected override async Task ExecuteAsync(CancellationToken arret)
        {
            try { await Task.Delay(PREMIER_DELAI, arret); } catch (OperationCanceledException) { return; }

            while (!arret.IsCancellationRequested)
            {
                try
                {
                    Verifier();
                }
                catch (Exception ex)
                {
                    // ex. script SQL pas encore joue : on journalise et on reessaiera a la prochaine periode
                    Log.Error("Relances automatiques : erreur lors de la verification : ", ex);
                }

                try { await Task.Delay(PERIODE, arret); } catch (OperationCanceledException) { return; }
            }
        }

        private void Verifier()
        {
            DateTime maintenant = DateTime.Now;
            if (_dernierJourExecute.Date == maintenant.Date) return;   // deja traite aujourd'hui

            var service = new NotificationsEmailService(_configuration);
            clsDonnee d = service.NouvelleConnexion();
            try
            {
                if (!service.RelancesActives(d)) return;
                if (maintenant.Hour < service.HeureRelances(d)) return;
                service.ExecuterRelances(d);
                _dernierJourExecute = maintenant.Date;
            }
            finally
            {
                try { d.pvgDeConnectionBase(); } catch { }
            }
        }
    }
}
