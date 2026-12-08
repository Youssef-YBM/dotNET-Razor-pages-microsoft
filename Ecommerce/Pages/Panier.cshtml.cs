using Ecommerce.Models;
using Ecommerce.Patterns.Devise;
using Ecommerce.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ecommerce.Pages;

public class PanierModel : PageModel
{
    private readonly IPanierService _panierService;
    private readonly DeviseFactory _deviseFactory;

    public PanierModel(IPanierService panierService, DeviseFactory deviseFactory)
    {
        _panierService = panierService;
        _deviseFactory = deviseFactory;
    }

    [TempData] public string? Message { get; set; }

    public Panier Panier { get; private set; } = new();
    public IDeviseStrategy Devise { get; private set; } = new MadStrategy();

    // Somme des sous-totaux affichés (prix unitaires déjà convertis et arrondis)
    public decimal Total => Panier.Lignes.Sum(l => Devise.Convertir(l.Produit!.Prix) * l.Quantite);

    public async Task OnGetAsync()
    {
        Devise = _deviseFactory.Creer(HttpContext.Session.GetString("Pays"));
        Panier = await _panierService.ObtenirAsync();
    }

    public async Task<IActionResult> OnPostModifierAsync(int id, int quantite)
    {
        Message = await _panierService.ModifierQuantiteAsync(id, quantite) ?? "Quantité mise à jour.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostCommanderAsync()
    {
        Message = await _panierService.CommanderAsync() ?? "Commande validée : le stock a été mis à jour.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRetirerAsync(int id)
    {
        await _panierService.RetirerAsync(id);
        Message = "Article retiré.";
        return RedirectToPage();
    }
}
