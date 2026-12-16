namespace Ecommerce.Services;

// Envoie un SMS au propriétaire de la boutique (numéro défini dans la configuration)
public interface ISmsService
{
    // Retourne true si le message est parti. Ne lève jamais d'exception :
    // un SMS qui échoue ne doit pas faire échouer une commande.
    Task<bool> EnvoyerAsync(string message);
}
