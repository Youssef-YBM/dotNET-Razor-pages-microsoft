using BenchmarkDotNet.Attributes;
using Ecommerce.Data;
using Ecommerce.Models;
using Ecommerce.Repositories;
using Ecommerce.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Caching.StackExchangeRedis;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

// Mesure le temps de lecture du catalogue : SQL Server, cache Redis, cache mémoire
[MemoryDiagnoser]
[SimpleJob(warmupCount: 5, iterationCount: 15)]
public class CatalogueBenchmark
{
    // Base séparée : la base de l'application n'est pas touchée
    private const string Sql = @"Server=(localdb)\MSSQLLocalDB;Database=EcommerceBench;Trusted_Connection=True;TrustServerCertificate=True";

    private DbContextOptions<AppDbContext> _options = null!;
    private RedisCache _redis = null!;
    private IDistributedCache _memoire = null!;

    [Params(4, 100, 1000)]
    public int NombreProduits;

    [GlobalSetup]
    public async Task Preparer()
    {
        _options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(Sql).Options;

        await using (var context = new AppDbContext(_options))
        {
            await context.Database.EnsureDeletedAsync();
            await context.Database.EnsureCreatedAsync();   // contient déjà 4 produits
            for (var i = 5; i <= NombreProduits; i++)
                context.Produits.Add(new Produit { Nom = $"Produit {i}", Description = "Description de test du produit.", Prix = 100, Stock = 10 });
            await context.SaveChangesAsync();
        }

        _redis = new RedisCache(Options.Create(new RedisCacheOptions { Configuration = "127.0.0.1:6379", InstanceName = "Bench:" }));
        _memoire = new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()));

        // Premier appel : remplit les caches
        foreach (var cache in new IDistributedCache[] { _redis, _memoire })
        {
            await cache.RemoveAsync(ProduitService.CleCache);
            await Lire(cache);
            if (await cache.GetAsync(ProduitService.CleCache) == null)
                throw new InvalidOperationException("Cache non rempli : Redis est-il démarré ?");
        }
    }

    [GlobalCleanup]
    public async Task Nettoyer()
    {
        await _redis.RemoveAsync(ProduitService.CleCache);
        _redis.Dispose();
        await using var context = new AppDbContext(_options);
        await context.Database.EnsureDeletedAsync();
    }

    [Benchmark(Baseline = true)]
    public async Task<int> SqlServer()
    {
        await using var context = new AppDbContext(_options);
        return (await context.Produits.AsNoTracking().ToListAsync()).Count;
    }

    [Benchmark]
    public Task<int> CacheRedis() => Lire(_redis);

    [Benchmark]
    public Task<int> CacheMemoire() => Lire(_memoire);

    // Utilise le même service que l'application
    private async Task<int> Lire(IDistributedCache cache)
    {
        await using var context = new AppDbContext(_options);
        var service = new ProduitService(new ProductRepository(context), cache, NullLogger<ProduitService>.Instance);
        return (await service.ObtenirTousAsync()).Count;
    }
}
