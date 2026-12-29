using Ecommerce.Services;
using Ecommerce.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ecommerce.Pages;

// Formulaire de création d'un produit
public class CreateProduitModel : PageModel
{
    private readonly IProduitService _produitService;

    public CreateProduitModel(IProduitService produitService) => _produitService = produitService;

    // Les champs du formulaire remplissent cet objet ; les attributs du modèle valident la saisie
    [BindProperty]
    public Produit Produit { get; set; } = new();

    [TempData] public string? Message { get; set; }

    public void OnGet() { }

    // Validation, enregistrement (le cache est vidé par le service), puis retour au catalogue
    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();

        Produit.Id = 0; // l'identifiant est attribué par SQL Server
        await _produitService.AjouterAsync(Produit);

        Message = "Produit enregistré.";
        return RedirectToPage("/Index");
    }
}
