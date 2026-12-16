using System.Net.Http.Headers;
using System.Text;
using Microsoft.Extensions.Options;

namespace Ecommerce.Services;

// Envoi réel via l'API REST de Twilio (aucun paquet supplémentaire : un simple HttpClient)
public class TwilioSmsService : ISmsService
{
    private readonly HttpClient _http;
    private readonly SmsOptions _options;
    private readonly ILogger<TwilioSmsService> _logger;

    public TwilioSmsService(HttpClient http, IOptions<SmsOptions> options, ILogger<TwilioSmsService> logger)
    {
        _http = http;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<bool> EnvoyerAsync(string message)
    {
        var o = _options;

        if (!SmsOptions.NumeroValide(o.NumeroAdmin) || !SmsOptions.NumeroValide(o.TwilioFrom)
            || string.IsNullOrWhiteSpace(o.TwilioAccountSid) || string.IsNullOrWhiteSpace(o.TwilioAuthToken))
        {
            _logger.LogWarning("SMS non envoyé : configuration Twilio incomplète ou numéro invalide (format +212600000000).");
            return false;
        }

        var url = $"{o.TwilioUrlBase.TrimEnd('/')}/2010-04-01/Accounts/{Uri.EscapeDataString(o.TwilioAccountSid)}/Messages.json";

        using var requete = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["To"] = o.NumeroAdmin,
                ["From"] = o.TwilioFrom,
                ["Body"] = message
            })
        };
        requete.Headers.Authorization = new AuthenticationHeaderValue("Basic",
            Convert.ToBase64String(Encoding.ASCII.GetBytes($"{o.TwilioAccountSid}:{o.TwilioAuthToken}")));

        try
        {
            using var reponse = await _http.SendAsync(requete);
            if (reponse.IsSuccessStatusCode) return true;

            _logger.LogWarning("SMS refusé par Twilio : code {Code}.", (int)reponse.StatusCode);
            return false;
        }
        catch (Exception ex)   // réseau coupé, délai dépassé...
        {
            _logger.LogWarning("SMS non envoyé : {Message}", ex.Message);
            return false;
        }
    }
}
