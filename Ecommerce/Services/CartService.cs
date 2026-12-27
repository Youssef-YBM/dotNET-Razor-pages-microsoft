using System.Globalization;
using System.Text.RegularExpressions;
using System.Text;
using Ecommerce.Data;
using Ecommerce.Models;
using Ecommerce.Patterns.Promotion;
using Ecommerce.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Services;

public class CartService : ICartService
{
    private const string CleSession = "PanierSessionId";
    private const string CleClient = "Client";
    private const string ClePromo = "CodePromo";
    private static readonly Regex NomValide = new("^[a-z0-9._-]{2,30}$");

    private readonly AppDbContext _context;
    private readonly IHttpContextAccessor _accessor;
    private readonly IProductRepository _products;
    private readonly PromotionFactory _promotions;
    private readonly IProduitService _produitService;
    private readonly INotificationService _notificationService;

    public CartService(AppDbContext context, IHttpContextAccessor accessor, IProductRepository products, PromotionFactory promotions,
                         IProduitService produitService, INotificationService notificationService)
    {
        _context = context;
        _accessor = accessor;
        _products = products;
        _promotions = promotions;
        _produitService = produitService;
        _notificationService = notificationService;
    }

    private ISession Session => _accessor.HttpContext!.Session;

    public string? Client => Session.GetString(CleClient);

    // Promotion choisie par le client (Strategy) : le code est gardé dans la session
    public IPromotionStrategy Promotion => _promotions.Creer(Session.GetString(ClePromo));

    public IReadOnlyCollection<IPromotionStrategy> PromotionsDisponibles => _promotions.Toutes;

    public string? AppliquerPromotion(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            Session.Remove(ClePromo);
            return null;
        }
        if (!_promotions.Existe(code)) return "Code promotion inconnu.";

        Session.SetString(ClePromo, code.Trim().ToUpperInvariant());
        return null;
    }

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
        var produit = await _products.GetByIdAsync(produitId);
        if (produit == null) return "Produit introuvable.";

        var panier = await ObtenirAsync();
        var ligne = panier.Lignes.FirstOrDefault(l => l.ProduitId == produitId);
        var quantite = (ligne?.Quantite ?? 0) + 1;

        var erreur = Verifier(produit, quantite);
        if (erreur != null) return erreur;

        if (panier.Id == 0)
        {
            panier.SessionId = Guid.NewGuid().ToString();
            panier.Client = Client;   // lié au client connecté (null si visiteur anonyme)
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

    // Connexion simplifiée (sans mot de passe) : le nom du client identifie son panier
    public async Task<string?> ConnecterAsync(string client)
    {
        client = (client ?? "").Trim().ToLowerInvariant();
        if (!NomValide.IsMatch(client))
            return "Nom invalide : 2 à 30 caractères (lettres, chiffres, point, tiret).";

        // Panier du visiteur anonyme (Id = 0 s'il n'existe pas). Si un autre client était déjà
        // connecté, son panier ne doit pas être repris : on l'ignore.
        var visiteur = Client == null ? await ObtenirAsync() : new Panier();
        Deconnecter();

        var panierClient = await _context.Paniers
            .Include(p => p.Lignes).ThenInclude(l => l.Produit)
            .FirstOrDefaultAsync(p => p.Client == client);

        if (panierClient == null)
        {
            // Premier passage : le panier du visiteur (s'il existe) devient celui du client
            if (visiteur.Id != 0)
            {
                visiteur.Client = client;
                await _context.SaveChangesAsync();
                Session.SetString(CleSession, visiteur.SessionId);
            }
        }
        else
        {
            // Le client a déjà un panier : on y ajoute celui du visiteur, puis on le supprime
            if (visiteur.Id != 0) Fusionner(visiteur, panierClient);
            await _context.SaveChangesAsync();
            Session.SetString(CleSession, panierClient.SessionId);
        }

        Session.SetString(CleClient, client);
        return null;
    }

    public void Deconnecter()
    {
        Session.Remove(CleClient);
        Session.Remove(CleSession);   // le panier reste en base, on le retrouvera à la connexion
    }

    // Additionne les quantités sans dépasser 30 ni le stock
    private void Fusionner(Panier visiteur, Panier panierClient)
    {
        foreach (var ligne in visiteur.Lignes)
        {
            var existante = panierClient.Lignes.FirstOrDefault(l => l.ProduitId == ligne.ProduitId);
            var quantite = Math.Min((existante?.Quantite ?? 0) + ligne.Quantite,
                                    Math.Min(LignePanier.QuantiteMax, ligne.Produit!.Stock));
            if (quantite < 1) continue;

            if (existante == null)
                panierClient.Lignes.Add(new LignePanier { ProduitId = ligne.ProduitId, Produit = ligne.Produit, Quantite = quantite });
            else
                existante.Quantite = quantite;
        }
        _context.Paniers.Remove(visiteur);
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

            // Le repository exécute UPDATE ... WHERE Stock >= quantite (pas de stock négatif)
            // Il utilise le même DbContext : l'opération fait partie de la transaction ci-dessus
            if (!await _products.DecrementStockAsync(produitId, quantite))   // sortie sans Commit : tout est annulé
                return $"Stock insuffisant pour « {ligne.Produit!.Nom} ».";
        }

        var remise = Promotion.CalculerRemise(panier);
        var message = ConstruireMessage(panier, remise);   // avant la suppression des lignes
        Session.Remove(ClePromo);                          // la promotion ne sert qu'une fois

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
    private static string ConstruireMessage(Panier panier, decimal remise)
    {
        var articles = string.Join(", ", panier.Lignes.Select(l => $"{l.Produit!.Nom} x{l.Quantite}"));
        var total = panier.SousTotal - remise;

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
