using Ecommerce.Services;
using Microsoft.AspNetCore.Mvc;

namespace Ecommerce.ViewComponents;

// Nombre d'articles du panier, affiché dans l'en-tête de toutes les pages
public class PanierCompteurViewComponent : ViewComponent
{
    private readonly ICartService _cartService;

    public PanierCompteurViewComponent(ICartService cartService) => _cartService = cartService;

    // Calcule le total des quantités ; la vue Default.cshtml l'affiche dans l'en-tête
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var panier = await _cartService.ObtenirAsync();
        return View(panier.Lignes.Sum(l => l.Quantite));
    }
}
