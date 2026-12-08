using Ecommerce.Services;
using Microsoft.AspNetCore.Mvc;

namespace Ecommerce.ViewComponents;

// Nombre d'articles du panier, affiché dans l'en-tête de toutes les pages
public class PanierCompteurViewComponent : ViewComponent
{
    private readonly IPanierService _panierService;

    public PanierCompteurViewComponent(IPanierService panierService) => _panierService = panierService;

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var panier = await _panierService.ObtenirAsync();
        return View(panier.Lignes.Sum(l => l.Quantite));
    }
}
