using System.Globalization;
using System.Text;
using Ecommerce.Data;
using Ecommerce.Models;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Services;

public class PanierService : IPanierService
{
    private const string CleSession = "PanierSessionId";

    private readonly AppDbContext _context;
    private readonly IHttpContextAccessor _accessor;
    private readonly IProduitService _produitService;
    private readonly INotificationService _notificationService;

    public PanierService(AppDbContext context, IHttpContextAccessor accessor,
                         IProduitService produitService, INotificationService notificationService)
    {
        _context = context;
        _accessor = accessor;
        _produitService = produitService;
        _notificationService = notificationService;
    }

    private ISession Session => _accessor.HttpContext!.Session;

    // Le panier lit toujours SQL Server (pas le cache) : le stock est à jour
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

    // Commande : diminue le stock puis vide le panier, tout ou rien (transaction)
    public async Task<string?> CommanderAsync()
    {
        var panier = await ObtenirAsync();
        if (panier.Lignes.Count == 0) return "Votre panier est vide.";

        await using var transaction = await _context.Database.BeginTransactionAsync();

        foreach (var ligne in panier.Lignes)
        {
            int produitId = ligne.ProduitId, quantite = ligne.Quantite;

            var erreur = Verifier(ligne.Produit!, quantite);
            if (erreur != null) return erreur;

            // UPDATE ... SET Stock = Stock - quantite WHERE Id = ... AND Stock >= quantite
            // La condition empêche un stock négatif si deux clients commandent en même temps
            var modifies = await _context.Produits
                .Where(p => p.Id == produitId && p.Stock >= quantite)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.Stock, p => p.Stock - quantite));

            if (modifies == 0)   // sortie sans Commit : tout est annulé
                return $"Stock insuffisant pour « {ligne.Produit!.Nom} ».";
        }

        var message = ConstruireMessage(panier);   // avant la suppression des lignes

        _context.LignesPanier.RemoveRange(panier.Lignes);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return "Ce panier vient d'être modifié ou déjà commandé.";
        }
        await transaction.CommitAsync();

        await _produitService.ViderCacheAsync();   // le stock a changé

        // La commande est déjà validée : le résultat de la notification ne la change pas
        await _notificationService.EnvoyerAsync("Nouvelle commande", message);
        return null;
    }

    // Texte de la notification : articles, total en MAD et produits dont le stock devient bas.
    // Sans accents : un SMS accentué est découpé en messages de 70 caractères au lieu de 160.
    private static string ConstruireMessage(Panier panier)
    {
        var articles = string.Join(", ", panier.Lignes.Select(l => $"{l.Produit!.Nom} x{l.Quantite}"));
        var total = panier.Lignes.Sum(l => l.Produit!.Prix * l.Quantite);

        var texte = new StringBuilder($"Nouvelle commande : {articles}. Total : {total.ToString("F2", CultureInfo.InvariantCulture)} DH.");

        // Produit.Stock contient encore l'ancien stock (la mise à jour SQL ne modifie pas l'objet)
        var bas = panier.Lignes
            .Select(l => (l.Produit!.Nom, Restant: l.Produit.Stock - l.Quantite))
            .Where(x => x.Restant <= 5)
            .Select(x => x.Restant == 0 ? $"{x.Nom} (rupture)" : $"{x.Nom} ({x.Restant})");
        if (bas.Any()) texte.Append($" Stock bas : {string.Join(", ", bas)}.");

        return SansAccents(texte.ToString(), 300);
    }

    private static string SansAccents(string texte, int longueurMax)
    {
        var sb = new StringBuilder();
        foreach (var c in texte.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
        }
        var resultat = sb.ToString().Normalize(NormalizationForm.FormC);
        return resultat.Length <= longueurMax ? resultat : resultat[..(longueurMax - 3)] + "...";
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
