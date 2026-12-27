using Ecommerce.Models;

namespace Ecommerce.Patterns.Promotion;

// Pattern Strategy : une façon de calculer la remise d'un panier.
// Les montants sont en MAD (devise de la base) ; la page convertit ensuite à la devise choisie.
public interface IPromotionStrategy
{
    string Code { get; }          // code saisi par le client
    string Libelle { get; }       // texte affiché
    decimal CalculerRemise(Panier panier);
}
