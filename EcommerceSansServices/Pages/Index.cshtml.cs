using System.Text.Json;
using Ecommerce.Data;
using Ecommerce.Models;
using Ecommerce.Patterns.Devise;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;

namespace Ecommerce.Pages;

// Version SANS services : la page fait tout (cache, SQL, règles du panier)
public class IndexModel : PageModel
{
    private readonly AppDbContext _context;
    private readonly IDistributedCache _cache;
    private readonly DeviseFactory _deviseFactory;

    public IndexModel(AppDbContext context, IDistributedCache cache, DeviseFactory deviseFactory)
    {
        _context = context;
        _cache = cache;
        _deviseFactory = deviseFactory;
    }

    [BindProperty(SupportsGet = true)] public string? MotCle { get; set; }
    [BindProperty(SupportsGet = true)] public decimal? PrixMax { get; set; }
    [BindProperty(SupportsGet = true)] public bool EnStock { get; set; }
    [BindProperty(SupportsGet = true)] public string? Tri { get; set; }

    [TempData] public string? Message { get; set; }

    public string Pays { get; private set; } = "MA";
    public IDeviseStrategy Devise { get; private set; } = new MadStrategy();
    public List<Produit> Produits { get; private set; } = new();

    public async Task OnGetAsync(string? pays)
    {
        if (pays != null && DeviseFactory.Pays.ContainsKey(pays))
        {
            HttpContext.Session.SetString("Pays", pays);
        }
        Pays = HttpContext.Session.GetString("Pays") ?? "MA";
        Devise = _deviseFactory.Creer(Pays);

        // ---- Lecture du catalogue : cache puis SQL ----
        List<Produit>? catalogue = null;
        try
        {
            var json = await _cache.GetStringAsync("produits");
            if (json != null) catalogue = JsonSerializer.Deserialize<List<Produit>>(json);
        }
        catch (Exception) { /* cache indisponible */ }

        if (catalogue == null)
        {
            catalogue = await _context.Produits.AsNoTracking().ToListAsync();
            try
            {
                await _cache.SetStringAsync("produits", JsonSerializer.Serialize(catalogue),
                    new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5) });
            }
            catch (Exception) { /* cache indisponible */ }
        }

        // ---- Filtres et tri ----
        IEnumerable<Produit> requete = catalogue;

        if (!string.IsNullOrWhiteSpace(MotCle))
            requete = requete.Where(p => p.Nom.Contains(MotCle, StringComparison.OrdinalIgnoreCase)
                                      || p.Description.Contains(MotCle, StringComparison.OrdinalIgnoreCase));

        if (PrixMax is >= 0 and <= 1000000)
        {
            var maxMad = Devise.VersMad(PrixMax.Value);
            requete = requete.Where(p => p.Prix <= maxMad);
        }

        if (EnStock)
            requete = requete.Where(p => p.Stock > 0);

        requete = Tri switch
        {
            "prix_asc" => requete.OrderBy(p => p.Prix),
            "prix_desc" => requete.OrderByDescending(p => p.Prix),
            _ => requete.OrderBy(p => p.Nom)
        };

        Produits = requete.ToList();
    }

    public async Task<IActionResult> OnPostAjouterAsync(int id)
    {
        Message = await AjouterAuPanierAsync(id) ?? "Produit ajouté au panier.";
        return RedirectToPage(new { MotCle, PrixMax, EnStock, Tri });
    }

    // ---- Règles du panier écrites dans la page ----
    private async Task<string?> AjouterAuPanierAsync(int produitId)
    {
        var produit = await _context.Produits.FindAsync(produitId);
        if (produit == null) return "Produit introuvable.";

        var sessionId = HttpContext.Session.GetString("PanierSessionId");
        var panier = await _context.Paniers
            .Include(p => p.Lignes)
            .FirstOrDefaultAsync(p => p.SessionId == sessionId);

        var ligne = panier?.Lignes.FirstOrDefault(l => l.ProduitId == produitId);
        var quantite = (ligne?.Quantite ?? 0) + 1;

        if (quantite > LignePanier.QuantiteMax)
            return $"La quantité doit être comprise entre 1 et {LignePanier.QuantiteMax}.";
        if (quantite > produit.Stock)
            return $"Stock insuffisant pour « {produit.Nom} » : {produit.Stock} disponible(s).";

        if (panier == null)
        {
            panier = new Panier { SessionId = Guid.NewGuid().ToString() };
            HttpContext.Session.SetString("PanierSessionId", panier.SessionId);
            _context.Paniers.Add(panier);
        }

        if (ligne == null)
            panier.Lignes.Add(new LignePanier { ProduitId = produitId, Produit = produit, Quantite = quantite });
        else
            ligne.Quantite = quantite;

        await _context.SaveChangesAsync();
        return null;
    }
}
