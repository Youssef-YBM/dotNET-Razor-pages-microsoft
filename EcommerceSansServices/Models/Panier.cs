using System.ComponentModel.DataAnnotations;

namespace Ecommerce.Models;

public class Panier
{
    public int Id { get; set; }

    // Identifie le visiteur (valeur gardée dans sa session)
    [Required]
    [StringLength(36)]
    public string SessionId { get; set; } = string.Empty;

    public List<LignePanier> Lignes { get; set; } = new();
}
