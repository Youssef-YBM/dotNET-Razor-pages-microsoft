using Ecommerce.Data;
using Ecommerce.Models;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Services;

// Les méthodes de modification retournent un message d'erreur, ou null si tout va bien
public class PanierService
{
    private const string CleSession = "PanierSessionId";

    private readonly AppDbContext _context;
    private readonly IHttpContextAccessor _accessor;

    public PanierService(AppDbContext context, IHttpContextAccessor accessor)
    {
        _context = context;
        _accessor = accessor;
    }

    private ISession Session => _accessor.HttpContext!.Session;

    public async Task<Panier> ObtenirAsync()
    {
        var sessionId = Session.GetString(CleSession);
        var panier = await _context.Paniers
            .Include(p => p.Lignes).ThenInclude(l => l.Produit)
            .FirstOrDefaultAsync(p => p.SessionId == sessionId);

        return panier ?? new Panier();
    }

    public async Task<string?> AjouterAsync(int produitId)
    {
        var produit = await _context.Produits.FindAsync(produitId);
        if (produit == null) return "Produit introuvable.";

        var panier = await ObtenirAsync();
        var ligne = panier.Lignes.FirstOrDefault(l => l.ProduitId == produitId);
        var quantite = (ligne?.Quantite ?? 0) + 1;

        var erreur = Verifier(produit, quantite);
        if (erreur != null) return erreur;

        if (panier.Id == 0)
        {
            panier.SessionId = Guid.NewGuid().ToString();
            Session.SetString(CleSession, panier.SessionId);
            _context.Paniers.Add(panier);
        }

        if (ligne == null)
        {
            panier.Lignes.Add(new LignePanier { ProduitId = produitId, Produit = produit, Quantite = quantite });
        }
        else
        {
            ligne.Quantite = quantite;
        }

        await _context.SaveChangesAsync();
        return null;
    }

    public async Task<string?> ModifierQuantiteAsync(int ligneId, int quantite)
    {
        // La recherche se fait dans le panier du visiteur uniquement
        var ligne = (await ObtenirAsync()).Lignes.FirstOrDefault(l => l.Id == ligneId);
        if (ligne == null) return "Article introuvable.";

        var erreur = Verifier(ligne.Produit!, quantite);
        if (erreur != null) return erreur;

        ligne.Quantite = quantite;
        await _context.SaveChangesAsync();
        return null;
    }

    public async Task RetirerAsync(int ligneId)
    {
        var ligne = (await ObtenirAsync()).Lignes.FirstOrDefault(l => l.Id == ligneId);
        if (ligne == null) return;

        _context.LignesPanier.Remove(ligne);
        await _context.SaveChangesAsync();
    }

    private static string? Verifier(Produit produit, int quantite)
    {
        if (quantite < 1 || quantite > LignePanier.QuantiteMax)
            return $"La quantité doit être comprise entre 1 et {LignePanier.QuantiteMax}.";
        if (quantite > produit.Stock)
            return $"Stock insuffisant pour « {produit.Nom} » : {produit.Stock} disponible(s).";
        return null;
    }
}
