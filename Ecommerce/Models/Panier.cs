using System.ComponentModel.DataAnnotations;

namespace Ecommerce.Models;

// Un panier = les articles qu'un visiteur prépare avant de commander.
// Il est enregistré en base (table Paniers) : c'est ce qui le rend persistant.
public class Panier
{
    // Clé primaire (générée par SQL Server)
    public int Id { get; set; }

    // Identifie le visiteur (valeur gardée dans sa session)
    [Required]
    [StringLength(36)]
    public string SessionId { get; set; } = string.Empty;

    // Nom du client connecté (null = panier d'un visiteur anonyme).
    // C'est lui qui permet de retrouver le panier après déconnexion / reconnexion.
    [StringLength(30)]
    public string? Client { get; set; }

    public List<LignePanier> Lignes { get; set; } = new();

    // Propriétés calculées (sans setter : EF Core ne les enregistre pas). Prix en MAD.
    public decimal SousTotal => Lignes.Sum(l => (l.Produit?.Prix ?? 0m) * l.Quantite);
    public int NombreArticles => Lignes.Sum(l => l.Quantite);
}
