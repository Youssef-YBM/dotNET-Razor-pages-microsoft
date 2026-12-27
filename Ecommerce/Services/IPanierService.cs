using Ecommerce.Models;

namespace Ecommerce.Services;

// Les méthodes qui retournent un texte donnent un message d'erreur, ou null si tout va bien
public interface IPanierService
{
    // Nom du client connecté (null si personne n'est connecté)
    string? Client { get; }

    Task<Panier> ObtenirAsync();
    Task<string?> AjouterAsync(int produitId);
    Task<string?> ModifierQuantiteAsync(int ligneId, int quantite);
    Task RetirerAsync(int ligneId);
    Task<string?> CommanderAsync();

    // Connexion : retrouve le panier du client (ou y rattache celui du visiteur)
    Task<string?> ConnecterAsync(string client);
    // Déconnexion : oublie le client dans la session, le panier reste en base
    void Deconnecter();
}
