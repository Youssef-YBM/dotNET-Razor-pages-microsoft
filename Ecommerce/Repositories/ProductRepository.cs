using Ecommerce.Data;
using Ecommerce.Models;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Repositories;

public class ProductRepository : IProductRepository
{
    private readonly AppDbContext _context;

    public ProductRepository(AppDbContext context) => _context = context;

    public Task<List<Produit>> GetAllAsync() => _context.Produits.AsNoTracking().ToListAsync();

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
