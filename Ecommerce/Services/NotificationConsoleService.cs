namespace Ecommerce.Services;

// Mode par défaut : rien n'est envoyé, la notification est écrite dans le journal (console)
public class NotificationConsoleService : INotificationService
{
    private readonly ILogger<NotificationConsoleService> _logger;

    public NotificationConsoleService(ILogger<NotificationConsoleService> logger) => _logger = logger;

    public Task<bool> EnvoyerAsync(string sujet, string message)
    {
        _logger.LogInformation("[Notification simulée] {Sujet} : {Message}", sujet, message);
        return Task.FromResult(true);
    }
}
