using Ecommerce.Models;

namespace Ecommerce.Services;

// Catalogue de produits (avec cache Redis).
public interface IProduitService
{
    // Lit le cache ; sinon la base, puis remplit le cache
    Task<List<Produit>> ObtenirTousAsync();
    // Enregistre un nouveau produit et vide le cache
    Task AjouterAsync(Produit produit);
    // À appeler après toute modification (ex. le stock change après une commande)
    Task ViderCacheAsync();
}
