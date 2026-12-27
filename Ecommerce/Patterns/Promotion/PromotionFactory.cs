namespace Ecommerce.Patterns.Promotion;

// Pattern Factory : retrouve la stratégie correspondant au code saisi
public class PromotionFactory
{
    private readonly IReadOnlyDictionary<string, IPromotionStrategy> _promotions;

    public PromotionFactory()
    {
        var liste = new IPromotionStrategy[]
        {
            new PourcentagePromotion("PROMO10", 10m),
            new MontantFixePromotion("BIENVENUE", 100m, 1000m),
            new RemiseQuantitePromotion("LOT3", 3, 15m)
        };
        _promotions = liste.ToDictionary(p => p.Code);
    }

    public IReadOnlyCollection<IPromotionStrategy> Toutes => _promotions.Values.ToList();

    // Code inconnu ou vide : aucune promotion
    public IPromotionStrategy Creer(string? code) =>
        code != null && _promotions.TryGetValue(code.Trim().ToUpperInvariant(), out var p) ? p : new AucunePromotion();

    public bool Existe(string? code) =>
        code != null && _promotions.ContainsKey(code.Trim().ToUpperInvariant());
}
