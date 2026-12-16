namespace Ecommerce.Services;

// Prévient le propriétaire de la boutique (SMS ou e-mail selon la configuration)
public interface INotificationService
{
    // Retourne true si la notification est partie. Ne lève jamais d'exception :
    // une notification qui échoue ne doit pas faire échouer une commande.
    Task<bool> EnvoyerAsync(string sujet, string message);
}
