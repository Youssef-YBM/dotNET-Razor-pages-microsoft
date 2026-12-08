using Ecommerce.Models;
using Ecommerce.Patterns.Devise;
using Ecommerce.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ecommerce.Pages;

public class IndexModel : PageModel
{
    private readonly IProduitService _produitService;
    private readonly IPanierService _panierService;
    private readonly DeviseFactory _deviseFactory;

    public IndexModel(IProduitService produitService, IPanierService panierService, DeviseFactory deviseFactory)
    {
        _produitService = produitService;
        _panierService = panierService;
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

        // Catalogue lu depuis le cache (ou SQL Server), puis filtré avec LINQ
        IEnumerable<Produit> requete = await _produitService.ObtenirTousAsync();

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
        Message = await _panierService.AjouterAsync(id) ?? "Produit ajouté au panier.";
        return RedirectToPage(new { MotCle, PrixMax, EnStock, Tri });
    }
}
