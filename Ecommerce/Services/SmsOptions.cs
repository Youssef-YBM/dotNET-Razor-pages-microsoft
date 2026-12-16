using System.Text.RegularExpressions;

namespace Ecommerce.Services;

// Section "Sms" de la configuration.
// Les identifiants Twilio se placent dans les user-secrets, jamais dans appsettings.json.
public class SmsOptions
{
    public const string Section = "Sms";

    // "Console" (par défaut : écrit le SMS dans le journal) ou "Twilio" (envoi réel)
    public string Fournisseur { get; set; } = "Console";

    // Numéro qui reçoit les SMS, au format international : +212600000000
    public string NumeroAdmin { get; set; } = "";

    public string TwilioAccountSid { get; set; } = "";
    public string TwilioAuthToken { get; set; } = "";
    public string TwilioFrom { get; set; } = "";
    public string TwilioUrlBase { get; set; } = "https://api.twilio.com";

    public static bool NumeroValide(string? numero) =>
        numero != null && Regex.IsMatch(numero, @"^\+[1-9]\d{7,14}$");

    // +212600000000 -> +2126*****000 (pour ne pas écrire le numéro complet dans les journaux)
    public static string Masquer(string numero) =>
        numero.Length <= 6 ? "***" : numero[..4] + new string('*', numero.Length - 7) + numero[^3..];
}
