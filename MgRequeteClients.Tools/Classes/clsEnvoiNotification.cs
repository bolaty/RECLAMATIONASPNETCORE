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
        private const int DELAI_SMTP_MS = 15000;

        public static void EnvoyerEmailEnArrierePlan(SmtpClient client, MailMessage message)
        {
            client.Timeout = DELAI_SMTP_MS;
            Task.Run(() =>
            {
                try
                {
                    client.Send(message);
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
