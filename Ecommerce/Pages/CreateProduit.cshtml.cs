using Ecommerce.Data;
using Ecommerce.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ecommerce.Pages;

public class CreateProduitModel : PageModel
{
    private readonly AppDbContext _context;

    public CreateProduitModel(AppDbContext context) => _context = context;

    [BindProperty]
    public Produit Produit { get; set; } = new();

    [TempData] public string? Message { get; set; }

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();

        Produit.Id = 0; // l'identifiant est attribué par SQL Server
        _context.Produits.Add(Produit);
        await _context.SaveChangesAsync();

        Message = "Produit enregistré.";
        return RedirectToPage("/Index");
    }
}
