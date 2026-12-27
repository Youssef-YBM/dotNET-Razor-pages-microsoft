using Ecommerce.Models;

namespace Ecommerce.Repositories;

// Pattern Repository : seul endroit qui connaît la table Produits.
// Les services demandent des produits sans savoir si ils viennent de SQL Server ou d'ailleurs.
public interface IProductRepository
{
    Task<List<Produit>> GetAllAsync();
    Task<Produit?> GetByIdAsync(int id);
    Task AddAsync(Produit produit);

    // Retire "quantite" au stock seulement s'il en reste assez. Retourne false sinon.
    Task<bool> DecrementStockAsync(int id, int quantite);
}
