using Ecommerce.Services;
using Ecommerce.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ecommerce.Pages;

public class CreateProduitModel : PageModel
{
    private readonly IProduitService _produitService;

    public CreateProduitModel(IProduitService produitService) => _produitService = produitService;

    [BindProperty]
    public Produit Produit { get; set; } = new();

    [TempData] public string? Message { get; set; }

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();

        Produit.Id = 0; // l'identifiant est attribué par SQL Server
        await _produitService.AjouterAsync(Produit);

        Message = "Produit enregistré.";
        return RedirectToPage("/Index");
    }
}
