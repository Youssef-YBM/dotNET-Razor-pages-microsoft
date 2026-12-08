using Ecommerce.Data;
using Ecommerce.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Caching.Distributed;

namespace Ecommerce.Pages;

public class CreateProduitModel : PageModel
{
    private readonly AppDbContext _context;
    private readonly IDistributedCache _cache;

    public CreateProduitModel(AppDbContext context, IDistributedCache cache)
    {
        _context = context;
        _cache = cache;
    }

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

        // La page doit penser elle-même à vider le cache
        try { await _cache.RemoveAsync("produits"); }
        catch (Exception) { /* cache indisponible */ }

        Message = "Produit enregistré.";
        return RedirectToPage("/Index");
    }
}
