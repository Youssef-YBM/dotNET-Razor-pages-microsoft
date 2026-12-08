using System.ComponentModel.DataAnnotations;

namespace Ecommerce.Models;

public class LignePanier : IValidatableObject
{
    public const int QuantiteMax = 30;

    public int Id { get; set; }

    public int PanierId { get; set; }
    public Panier? Panier { get; set; }

    public int ProduitId { get; set; }
    public Produit? Produit { get; set; }

    [Range(1, QuantiteMax, ErrorMessage = "La quantité doit être comprise entre 1 et 30.")]
    public int Quantite { get; set; }

    // Vérification du stock
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Produit != null && Quantite > Produit.Stock)
        {
            yield return new ValidationResult(
                $"Stock insuffisant pour « {Produit.Nom} » : {Produit.Stock} disponible(s).",
                new[] { nameof(Quantite) });
        }
    }
}
