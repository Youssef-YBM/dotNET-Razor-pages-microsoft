using Ecommerce.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ecommerce.Pages;

public class ConnexionModel : PageModel
{
    private readonly IPanierService _panierService;

    public ConnexionModel(IPanierService panierService) => _panierService = panierService;

    [BindProperty] public string Nom { get; set; } = string.Empty;

    [TempData] public string? Message { get; set; }

    public string? Client => _panierService.Client;

    public async Task<IActionResult> OnPostAsync()
    {
        var erreur = await _panierService.ConnecterAsync(Nom);
        if (erreur != null)
        {
            Message = erreur;
            return RedirectToPage();
        }
        return RedirectToPage("/Panier");   // le panier retrouvé s'affiche directement
    }

    public IActionResult OnPostDeconnexion()
    {
        _panierService.Deconnecter();
        Message = "Vous êtes déconnecté. Votre panier est conservé.";
        return RedirectToPage();
    }
}
