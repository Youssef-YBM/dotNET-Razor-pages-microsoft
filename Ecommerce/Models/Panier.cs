using System.ComponentModel.DataAnnotations;

namespace Ecommerce.Models;

public class Panier
{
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
}
