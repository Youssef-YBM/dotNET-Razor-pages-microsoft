using System.Net.Mail;
using System.Text.RegularExpressions;

namespace Ecommerce.Services;

// Section "Notification" de la configuration.
// Numéros, adresses et mots de passe se placent dans les user-secrets, jamais dans appsettings.json.
public class NotificationOptions
{
    public const string Section = "Notification";

    // "Console" (par défaut : écrit dans le journal), "Twilio" (SMS) ou "Gmail" (e-mail)
    public string Fournisseur { get; set; } = "Console";

    // --- Twilio (SMS) ---
    public string NumeroAdmin { get; set; } = "";          // format international : +212600000000
    public string TwilioAccountSid { get; set; } = "";
    public string TwilioAuthToken { get; set; } = "";
    public string TwilioFrom { get; set; } = "";
    public string TwilioUrlBase { get; set; } = "https://api.twilio.com";

    // --- Gmail (SMTP) ---
    public string GmailUtilisateur { get; set; } = "";             // adresse qui envoie
    public string GmailMotDePasseApplication { get; set; } = "";   // mot de passe d'application (16 caractères)
    public string EmailAdmin { get; set; } = "";                   // destinataire ; vide = la même adresse
    public string GmailHote { get; set; } = "smtp.gmail.com";
    public int GmailPort { get; set; } = 587;
    public bool GmailSsl { get; set; } = true;

    public static bool NumeroValide(string? numero) =>
        numero != null && Regex.IsMatch(numero, @"^\+[1-9]\d{7,14}$");

    public static bool EmailValide(string? adresse) =>
        !string.IsNullOrWhiteSpace(adresse) && MailAddress.TryCreate(adresse, out _);
}
