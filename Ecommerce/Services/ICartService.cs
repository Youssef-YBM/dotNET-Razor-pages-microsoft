using Ecommerce.Models;
using Ecommerce.Patterns.Promotion;

namespace Ecommerce.Services;

// Contrat du service panier : les pages dépendent de cette interface, pas de CartService.
// Les méthodes qui retournent un texte donnent un message d'erreur, ou null si tout va bien
public interface ICartService
{
    // Nom du client connecté (null si personne n'est connecté)
    string? Client { get; }

    // Panier du visiteur courant (vide si rien n'a encore été ajouté)
    Task<Panier> ObtenirAsync();

    // Ajoute 1 exemplaire d'un produit (quantité 1 à 30, dans la limite du stock)
    Task<string?> AjouterAsync(int produitId);

    // Change la quantité d'une ligne du panier
    Task<string?> ModifierQuantiteAsync(int ligneId, int quantite);

    // Supprime une ligne du panier
    Task RetirerAsync(int ligneId);

    // Valide la commande : stock diminué, panier vidé, propriétaire prévenu (tout ou rien)
    Task<string?> CommanderAsync();

    // Connexion : retrouve le panier du client (ou y rattache celui du visiteur)
    Task<string?> ConnecterAsync(string client);

    // Déconnexion : oublie le client dans la session, le panier reste en base
    void Deconnecter();

    // Promotions (pattern Strategy)
    IPromotionStrategy Promotion { get; }                                 // promotion active (ou « aucune »)
    IReadOnlyCollection<IPromotionStrategy> PromotionsDisponibles { get; } // codes proposés au client
    string? AppliquerPromotion(string? code);                             // retourne un message d'erreur, ou null
}
