using Microsoft.Extensions.Options;

namespace Ecommerce.Services;

// Mode par défaut : aucun SMS réel, le message est écrit dans le journal (console)
public class SmsConsoleService : ISmsService
{
    private readonly SmsOptions _options;
    private readonly ILogger<SmsConsoleService> _logger;

    public SmsConsoleService(IOptions<SmsOptions> options, ILogger<SmsConsoleService> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public Task<bool> EnvoyerAsync(string message)
    {
        _logger.LogInformation("[SMS simulé] vers {Numero} : {Message}",
            string.IsNullOrEmpty(_options.NumeroAdmin) ? "(numéro non configuré)" : SmsOptions.Masquer(_options.NumeroAdmin),
            message);
        return Task.FromResult(true);
    }
}
