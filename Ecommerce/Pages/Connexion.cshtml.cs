using Ecommerce.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ecommerce.Pages;

public class ConnexionModel : PageModel
{
    private readonly ICartService _cartService;

    public ConnexionModel(ICartService cartService) => _cartService = cartService;

    [BindProperty] public string Nom { get; set; } = string.Empty;

    [TempData] public string? Message { get; set; }

    public string? Client => _cartService.Client;

    public async Task<IActionResult> OnPostAsync()
    {
        var erreur = await _cartService.ConnecterAsync(Nom);
        if (erreur != null)
        {
            Message = erreur;
            return RedirectToPage();
        }
        return RedirectToPage("/Panier");   // le panier retrouvé s'affiche directement
    }

    public IActionResult OnPostDeconnexion()
    {
        _cartService.Deconnecter();
        Message = "Vous êtes déconnecté. Votre panier est conservé.";
        return RedirectToPage();
    }
}
