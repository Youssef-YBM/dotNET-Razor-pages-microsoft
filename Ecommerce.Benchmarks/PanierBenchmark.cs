using BenchmarkDotNet.Attributes;
using Ecommerce.Data;
using Ecommerce.Models;
using Ecommerce.Patterns.Promotion;
using Microsoft.EntityFrameworkCore;

// Mesure les opérations du panier (SQL Server) et le coût d'une stratégie de promotion
[MemoryDiagnoser]
[SimpleJob(warmupCount: 3, iterationCount: 12)]
public class PanierBenchmark
{
    private const string Sql = @"Server=(localdb)\MSSQLLocalDB;Database=EcommerceBench;Trusted_Connection=True;TrustServerCertificate=True";

    private DbContextOptions<AppDbContext> _options = null!;
    private int _ligneId;
    private int _quantite = 1;
    private int _produitLibre;
    private Panier _panierMemoire = null!;
    private readonly IPromotionStrategy _promotion = new PourcentagePromotion("PROMO10", 10m);

    [Params(1, 10, 30)]
    public int Lignes;

    [GlobalSetup]
    public async Task Preparer()
    {
        _options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(Sql).Options;

        await using var context = new AppDbContext(_options);
        await context.Database.EnsureDeletedAsync();
        await context.Database.EnsureCreatedAsync();

        // 31 produits (4 de départ + 27) : 30 dans le panier, 1 libre pour l'ajout
        for (var i = 5; i <= 31; i++)
            context.Produits.Add(new Produit { Nom = $"Produit {i}", Description = "Produit de test.", Prix = 100, Stock = 1000 });
        await context.SaveChangesAsync();
        foreach (var p in await context.Produits.Where(p => p.Stock < 1000).ToListAsync()) p.Stock = 1000;
        await context.SaveChangesAsync();

        var produits = await context.Produits.OrderBy(p => p.Id).ToListAsync();
        var panier = new Panier { SessionId = Guid.NewGuid().ToString(), Client = "bench" };
        foreach (var p in produits.Take(Lignes))
            panier.Lignes.Add(new LignePanier { ProduitId = p.Id, Produit = p, Quantite = 2 });
        context.Paniers.Add(panier);
        await context.SaveChangesAsync();

        _ligneId = panier.Lignes.First().Id;
        _produitLibre = produits.Last().Id;          // pas dans le panier quand Lignes < 31
        _panierMemoire = panier;
    }

    [GlobalCleanup]
    public async Task Nettoyer()
    {
        await using var context = new AppDbContext(_options);
        await context.Database.EnsureDeletedAsync();
    }

    // Retrouver le panier d'un client (colonne Client indexée) avec ses lignes et produits
    [Benchmark(Baseline = true)]
    public async Task<int> RetrouverPanierDuClient()
    {
        await using var context = new AppDbContext(_options);
        var panier = await context.Paniers
            .Include(p => p.Lignes).ThenInclude(l => l.Produit)
            .AsNoTracking()
            .FirstAsync(p => p.Client == "bench");
        return panier.Lignes.Count;
    }

    // Modifier la quantité d'une ligne : lecture + validation + UPDATE
    [Benchmark]
    public async Task ModifierQuantite()
    {
        await using var context = new AppDbContext(_options);
        var ligne = await context.LignesPanier.Include(l => l.Produit).FirstAsync(l => l.Id == _ligneId);
        _quantite = _quantite % 29 + 1;
        ligne.Quantite = _quantite;
        await context.SaveChangesAsync();
    }

    // Ajouter puis retirer une ligne
    [Benchmark]
    public async Task AjouterEtRetirerUneLigne()
    {
        await using var context = new AppDbContext(_options);
        var panierId = _panierMemoire.Id;
        var ligne = new LignePanier { PanierId = panierId, ProduitId = _produitLibre, Quantite = 1 };
        context.LignesPanier.Add(ligne);
        await context.SaveChangesAsync();
        context.LignesPanier.Remove(ligne);
        await context.SaveChangesAsync();
    }

    // Calcul de la remise (en mémoire) : le pattern Strategy ne coûte presque rien
    [Benchmark]
    public decimal CalculerPromotion() => _promotion.CalculerRemise(_panierMemoire);
}
