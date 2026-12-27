using Ecommerce.Models;

namespace Ecommerce.Patterns.Promotion;

// PROMO10 : 10 % sur tout le panier
public class PourcentagePromotion : IPromotionStrategy
{
    private readonly decimal _pourcentage;

    public PourcentagePromotion(string code, decimal pourcentage)
    {
        Code = code;
        _pourcentage = pourcentage;
    }

    public string Code { get; }
    public string Libelle => $"{_pourcentage:0.##} % de remise";
    public decimal CalculerRemise(Panier panier) => Math.Round(panier.SousTotal * _pourcentage / 100m, 2);
}
