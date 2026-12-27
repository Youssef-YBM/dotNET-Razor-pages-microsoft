using Ecommerce.Models;

namespace Ecommerce.Patterns.Promotion;

public class AucunePromotion : IPromotionStrategy
{
    public string Code => "";
    public string Libelle => "Aucune promotion";
    public decimal CalculerRemise(Panier panier) => 0m;
}
