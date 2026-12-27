using System.Text.Json;
using Ecommerce.Repositories;
using Ecommerce.Models;
using Microsoft.Extensions.Caching.Distributed;

namespace Ecommerce.Services;

// Catalogue avec cache (stratégie "cache-aside") :
// on lit le cache ; s'il est vide, on lit SQL Server puis on remplit le cache.
public class ProduitService : IProduitService
{
    public const string CleCache = "produits";

    private readonly IProductRepository _repository;
    private readonly IDistributedCache _cache;
    private readonly ILogger<ProduitService> _logger;

    // Les dépendances sont fournies par le conteneur (injection par constructeur)
    public ProduitService(IProductRepository repository, IDistributedCache cache, ILogger<ProduitService> logger)
    {
        _repository = repository;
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

        var produits = await _repository.GetAllAsync();   // lecture SQL (via le repository)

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
        await _repository.AddAsync(produit);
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
