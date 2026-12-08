using Ecommerce.Data;
using Ecommerce.Models;
using Ecommerce.Patterns.Devise;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;

namespace Ecommerce.Pages;

// Version SANS services : la page contient la logique du panier et de la commande
public class PanierModel : PageModel
{
    private readonly AppDbContext _context;
    private readonly IDistributedCache _cache;
    private readonly DeviseFactory _deviseFactory;

    public PanierModel(AppDbContext context, IDistributedCache cache, DeviseFactory deviseFactory)
    {
        _context = context;
        _cache = cache;
        _deviseFactory = deviseFactory;
    }

    [TempData] public string? Message { get; set; }

    public Panier Panier { get; private set; } = new();
    public IDeviseStrategy Devise { get; private set; } = new MadStrategy();

    public decimal Total => Panier.Lignes.Sum(l => Devise.Convertir(l.Produit!.Prix) * l.Quantite);

    public async Task OnGetAsync()
    {
        Devise = _deviseFactory.Creer(HttpContext.Session.GetString("Pays"));
        Panier = await ObtenirPanierAsync();
    }

    private async Task<Panier> ObtenirPanierAsync()
    {
        var sessionId = HttpContext.Session.GetString("PanierSessionId");
        var panier = await _context.Paniers
            .Include(p => p.Lignes).ThenInclude(l => l.Produit)
            .FirstOrDefaultAsync(p => p.SessionId == sessionId);

        return panier ?? new Panier();
    }

    public async Task<IActionResult> OnPostModifierAsync(int id, int quantite)
    {
        var ligne = (await ObtenirPanierAsync()).Lignes.FirstOrDefault(l => l.Id == id);

        if (ligne == null)
            Message = "Article introuvable.";
        else if (quantite < 1 || quantite > LignePanier.QuantiteMax)
            Message = $"La quantité doit être comprise entre 1 et {LignePanier.QuantiteMax}.";
        else if (quantite > ligne.Produit!.Stock)
            Message = $"Stock insuffisant pour « {ligne.Produit.Nom} » : {ligne.Produit.Stock} disponible(s).";
        else
        {
            ligne.Quantite = quantite;
            await _context.SaveChangesAsync();
            Message = "Quantité mise à jour.";
        }
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRetirerAsync(int id)
    {
        var ligne = (await ObtenirPanierAsync()).Lignes.FirstOrDefault(l => l.Id == id);
        if (ligne != null)
        {
            _context.LignesPanier.Remove(ligne);
            await _context.SaveChangesAsync();
        }
        Message = "Article retiré.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostCommanderAsync()
    {
        var panier = await ObtenirPanierAsync();
        if (panier.Lignes.Count == 0)
        {
            Message = "Votre panier est vide.";
            return RedirectToPage();
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();

        foreach (var ligne in panier.Lignes)
        {
            int produitId = ligne.ProduitId, quantite = ligne.Quantite;

            var modifies = quantite is < 1 or > LignePanier.QuantiteMax ? 0 : await _context.Produits
                .Where(p => p.Id == produitId && p.Stock >= quantite)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.Stock, p => p.Stock - quantite));

            if (modifies == 0)   // sortie sans Commit : tout est annulé
            {
                Message = $"Stock insuffisant pour « {ligne.Produit!.Nom} ».";
                return RedirectToPage();
            }
        }

        _context.LignesPanier.RemoveRange(panier.Lignes);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            Message = "Ce panier vient d'être modifié ou déjà commandé.";
            return RedirectToPage();
        }
        await transaction.CommitAsync();

        try { await _cache.RemoveAsync("produits"); }
        catch (Exception) { /* cache indisponible */ }

        Message = "Commande validée : le stock a été mis à jour.";
        return RedirectToPage();
    }
}
