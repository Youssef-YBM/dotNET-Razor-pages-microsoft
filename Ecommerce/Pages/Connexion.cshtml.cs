using Ecommerce.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ecommerce.Pages;

// Page de connexion (simplifiée, sans mot de passe) : le nom du client permet de retrouver son panier.
public class ConnexionModel : PageModel
{
    private readonly ICartService _cartService;

    public ConnexionModel(ICartService cartService) => _cartService = cartService;

    // Valeur du champ « Nom » du formulaire (liaison automatique)
    [BindProperty] public string Nom { get; set; } = string.Empty;

    [TempData] public string? Message { get; set; }

    public string? Client => _cartService.Client;

    // Connexion : si le nom est valide, on affiche directement le panier retrouvé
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

    // Déconnexion : le panier reste enregistré en base
    public IActionResult OnPostDeconnexion()
    {
        _cartService.Deconnecter();
        Message = "Vous êtes déconnecté. Votre panier est conservé.";
        return RedirectToPage();
    }
}
