using Ecommerce.Models;

namespace Ecommerce.Services;

// Les méthodes qui retournent un texte donnent un message d'erreur, ou null si tout va bien
public interface IPanierService
{
    Task<Panier> ObtenirAsync();
    Task<string?> AjouterAsync(int produitId);
    Task<string?> ModifierQuantiteAsync(int ligneId, int quantite);
    Task RetirerAsync(int ligneId);
    Task<string?> CommanderAsync();
}
