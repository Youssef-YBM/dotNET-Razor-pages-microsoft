using Ecommerce.Data;
using Ecommerce.Models;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Repositories;

// Implémentation du repository avec Entity Framework Core.
// C'est la seule classe qui écrit des requêtes sur la table Produits.
public class ProductRepository : IProductRepository
{
    private readonly AppDbContext _context;

    public ProductRepository(AppDbContext context) => _context = context;

    // AsNoTracking : lecture seule, plus rapide (EF ne suit pas les objets pour les modifier)
    public Task<List<Produit>> GetAllAsync() => _context.Produits.AsNoTracking().ToListAsync();

    // FindAsync cherche par clé primaire (et dans le cache d'EF avant d'interroger la base)
    public async Task<Produit?> GetByIdAsync(int id) => await _context.Produits.FindAsync(id);

    public async Task AddAsync(Produit produit)
    {
        _context.Produits.Add(produit);
        await _context.SaveChangesAsync();
    }

    // UPDATE ... SET Stock = Stock - quantite WHERE Id = ... AND Stock >= quantite
    // La condition empêche un stock négatif si deux clients commandent en même temps.
    // Utilise le même DbContext que le panier : l'opération fait partie de sa transaction.
    public async Task<bool> DecrementStockAsync(int id, int quantite)
    {
        var modifies = await _context.Produits
            .Where(p => p.Id == id && p.Stock >= quantite)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.Stock, p => p.Stock - quantite));
        return modifies > 0;
    }
}
