using Ecommerce.Models;

namespace Ecommerce.Patterns.Promotion;

// BIENVENUE : 100 MAD de remise pour un panier d'au moins 1000 MAD
public class MontantFixePromotion : IPromotionStrategy
{
    private readonly decimal _montant;
    private readonly decimal _minimum;

    public MontantFixePromotion(string code, decimal montant, decimal minimum)
    {
        Code = code;
        _montant = montant;
        _minimum = minimum;
    }

    public string Code { get; }
    public string Libelle => $"{_montant:0.##} MAD de remise dès {_minimum:0.##} MAD d'achat";
    public decimal CalculerRemise(Panier panier) => panier.SousTotal >= _minimum ? _montant : 0m;
}
