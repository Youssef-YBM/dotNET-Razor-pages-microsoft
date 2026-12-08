using Ecommerce.Models;

namespace Ecommerce.Services;

public interface IProduitService
{
    Task<List<Produit>> ObtenirTousAsync();
    Task AjouterAsync(Produit produit);
    Task ViderCacheAsync();
}
