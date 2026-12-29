using System.ComponentModel.DataAnnotations;

namespace Ecommerce.Models;

// Une ligne du panier = un produit + la quantité choisie.
// La classe valide elle-même ses données (IValidatableObject).
public class LignePanier : IValidatableObject
{
    // Quantité maximale par produit et par panier
    public const int QuantiteMax = 30;

    public int Id { get; set; }

    // Clé étrangère vers le panier + propriété de navigation (relation 1-N)
    public int PanierId { get; set; }
    public Panier? Panier { get; set; }

    // Clé étrangère vers le produit + propriété de navigation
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
