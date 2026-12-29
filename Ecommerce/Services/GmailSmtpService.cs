using System.Net;
using System.Net.Mail;
using System.Text;
using Microsoft.Extensions.Options;

namespace Ecommerce.Services;

// Envoi d'un e-mail par le serveur SMTP de Gmail (gratuit).
// Il faut la validation en deux étapes sur le compte Google et un "mot de passe d'application".
public class GmailSmtpService : INotificationService
{
    private readonly NotificationOptions _options;
    private readonly ILogger<GmailSmtpService> _logger;

    public GmailSmtpService(IOptions<NotificationOptions> options, ILogger<GmailSmtpService> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    // Étapes : 1) configuration complète ? 2) connexion SMTP sécurisée 3) envoi limité à 8 s.
    // Toute erreur est attrapée : la commande ne dépend jamais de la notification.
    public async Task<bool> EnvoyerAsync(string sujet, string message)
    {
        var o = _options;
        var destinataire = string.IsNullOrWhiteSpace(o.EmailAdmin) ? o.GmailUtilisateur : o.EmailAdmin;

        if (!NotificationOptions.EmailValide(o.GmailUtilisateur) || !NotificationOptions.EmailValide(destinataire)
            || string.IsNullOrWhiteSpace(o.GmailMotDePasseApplication))
        {
            _logger.LogWarning("E-mail non envoyé : configuration Gmail incomplète (adresse ou mot de passe d'application).");
            return false;
        }

        try
        {
            using var client = new SmtpClient(o.GmailHote, o.GmailPort)
            {
                EnableSsl = o.GmailSsl,
                // Google affiche le mot de passe d'application par groupes de 4 caractères séparés par des espaces
                Credentials = new NetworkCredential(o.GmailUtilisateur, o.GmailMotDePasseApplication.Replace(" ", ""))
            };
            using var mail = new MailMessage(o.GmailUtilisateur, destinataire, sujet, message)
            {
                SubjectEncoding = Encoding.UTF8,
                BodyEncoding = Encoding.UTF8
            };

            using var delai = new CancellationTokenSource(TimeSpan.FromSeconds(8));
            await client.SendMailAsync(mail, delai.Token);
            return true;
        }
        catch (Exception ex)   // identifiants refusés, réseau coupé, délai dépassé...
        {
            // L'exception interne donne la vraie raison (ex. "5.7.8 Username and Password not accepted")
            var raison = ex.InnerException == null ? ex.Message : $"{ex.Message} ({ex.InnerException.Message})";
            _logger.LogWarning("E-mail non envoyé : {Message}", raison);
            return false;
        }
    }
}
