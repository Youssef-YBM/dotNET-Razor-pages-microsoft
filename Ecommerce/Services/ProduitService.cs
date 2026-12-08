using System.Text.Json;
using Ecommerce.Data;
using Ecommerce.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;

namespace Ecommerce.Services;

// Catalogue avec cache (stratégie "cache-aside") :
// on lit le cache ; s'il est vide, on lit SQL Server puis on remplit le cache.
public class ProduitService : IProduitService
{
    public const string CleCache = "produits";

    private readonly AppDbContext _context;
    private readonly IDistributedCache _cache;
    private readonly ILogger<ProduitService> _logger;

    // Les dépendances sont fournies par le conteneur (injection par constructeur)
    public ProduitService(AppDbContext context, IDistributedCache cache, ILogger<ProduitService> logger)
    {
        _context = context;
        _cache = cache;
        _logger = logger;
    }

    public async Task<List<Produit>> ObtenirTousAsync()
    {
        try
        {
            var json = await _cache.GetStringAsync(CleCache);
            if (json != null)
                return JsonSerializer.Deserialize<List<Produit>>(json)!;   // trouvé dans le cache
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Cache indisponible (lecture) : {Message}", ex.Message);
        }

        var produits = await _context.Produits.AsNoTracking().ToListAsync();   // lecture SQL

        try
        {
            await _cache.SetStringAsync(CleCache, JsonSerializer.Serialize(produits),
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5) });
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Cache indisponible (écriture) : {Message}", ex.Message);
        }

        return produits;
    }

    public async Task AjouterAsync(Produit produit)
    {
        _context.Produits.Add(produit);
        await _context.SaveChangesAsync();
        await ViderCacheAsync();
    }

    // A appeler après chaque modification, pour ne pas afficher d'anciennes données
    public async Task ViderCacheAsync()
    {
        try
        {
            await _cache.RemoveAsync(CleCache);
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Cache indisponible (suppression) : {Message}", ex.Message);
        }
    }
}
