using Ecommerce.Models;
using Ecommerce.Patterns.Devise;
using Ecommerce.Patterns.Promotion;
using Ecommerce.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ecommerce.Pages;

public class PanierModel : PageModel
{
    private readonly ICartService _cartService;
    private readonly DeviseFactory _deviseFactory;

    public PanierModel(ICartService cartService, DeviseFactory deviseFactory)
    {
        _cartService = cartService;
        _deviseFactory = deviseFactory;
    }

    [TempData] public string? Message { get; set; }

    public Panier Panier { get; private set; } = new();
    public IDeviseStrategy Devise { get; private set; } = new MadStrategy();

    // Somme des sous-totaux affichés (prix unitaires déjà convertis et arrondis)
    public decimal Total => Panier.Lignes.Sum(l => Devise.Convertir(l.Produit!.Prix) * l.Quantite);

    // Remise calculée en MAD par la stratégie choisie, puis convertie dans la devise affichée
    public IPromotionStrategy Promotion { get; private set; } = new AucunePromotion();
    public decimal Remise => Math.Min(Total, Devise.Convertir(Promotion.CalculerRemise(Panier)));
    public decimal TotalAPayer => Total - Remise;
    public IReadOnlyCollection<IPromotionStrategy> PromotionsDisponibles => _cartService.PromotionsDisponibles;

    public async Task OnGetAsync()
    {
        Devise = _deviseFactory.Creer(HttpContext.Session.GetString("Pays"));
        Panier = await _cartService.ObtenirAsync();
        Promotion = _cartService.Promotion;
    }

    public async Task<IActionResult> OnPostModifierAsync(int id, int quantite)
    {
        Message = await _cartService.ModifierQuantiteAsync(id, quantite) ?? "Quantité mise à jour.";
        return RedirectToPage();
    }

    public IActionResult OnPostPromotion(string? code)
    {
        Message = _cartService.AppliquerPromotion(code) ?? (string.IsNullOrWhiteSpace(code) ? "Promotion retirée." : "Promotion appliquée.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostCommanderAsync()
    {
        Message = await _cartService.CommanderAsync() ?? "Commande validée : le stock a été mis à jour.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRetirerAsync(int id)
    {
        await _cartService.RetirerAsync(id);
        Message = "Article retiré.";
        return RedirectToPage();
    }
}
