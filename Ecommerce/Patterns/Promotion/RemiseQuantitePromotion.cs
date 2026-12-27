using Ecommerce.Models;

namespace Ecommerce.Patterns.Promotion;

// LOT3 : 15 % si le panier contient au moins 3 articles (quantités additionnées)
public class RemiseQuantitePromotion : IPromotionStrategy
{
    private readonly int _minimumArticles;
    private readonly decimal _pourcentage;

    public RemiseQuantitePromotion(string code, int minimumArticles, decimal pourcentage)
    {
        Code = code;
        _minimumArticles = minimumArticles;
        _pourcentage = pourcentage;
    }

    public string Code { get; }
    public string Libelle => $"{_pourcentage:0.##} % de remise dès {_minimumArticles} articles";
    public decimal CalculerRemise(Panier panier) =>
        panier.NombreArticles >= _minimumArticles ? Math.Round(panier.SousTotal * _pourcentage / 100m, 2) : 0m;
}
