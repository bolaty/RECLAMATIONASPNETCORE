using System;
using System.Net.Mail;
using System.Reflection;
using System.Threading.Tasks;
using log4net;

namespace MgRequeteClients.Tools.Classes
{
    /// <summary>
    /// DEV-10 : envoi des e-mails de notification en tache de fond, avec un delai maximal.
    /// L'utilisateur n'attend plus le serveur SMTP ; un echec d'envoi est journalise et n'annule plus l'enregistrement.
    /// </summary>
    public static class clsEnvoiNotification
    {
        private static readonly ILog Log = LogManager.GetLogger(MethodBase.GetCurrentMethod().DeclaringType);

        /// <summary>Delai maximal d'un envoi SMTP (avant : 100 s par defaut).</summary>
        private const int DELAI_SMTP_MS = 60000; //04/12/2026 jijo (etait : 15000) : l'envoi est en arriere-plan, l'utilisateur n'attend pas ; 15 s abandonnait des e-mails (attribution d'etape) quand le serveur SMTP repond lentement

        public static void EnvoyerEmailEnArrierePlan(SmtpClient client, MailMessage message)
        {
            client.Timeout = DELAI_SMTP_MS;
            string destinataires = message.To.ToString(); //04/12/2026 jijo : relu avant l'envoi (le message est libere ensuite)
            string sujet = message.Subject;
            Task.Run(() =>
            {
                try
                {
                    client.Send(message);
                    Log.Info("E-mail envoye a " + destinataires + " (« " + sujet + " »)."); //04/12/2026 jijo : trace des envois reussis
                }
                catch (Exception ex)
                {
                    Log.Error("Envoi d'e-mail en arriere-plan en echec : ", ex);
                }
                finally
                {
                    message.Dispose();
                    client.Dispose();
                }
            });
        }
    }
}
