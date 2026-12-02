namespace Ecommerce.Patterns.Devise;

// Pattern Factory : choisit la stratégie selon le pays
public class DeviseFactory
{
    public static readonly IReadOnlyDictionary<string, string> Pays = new Dictionary<string, string>
    {
        ["MA"] = "Maroc (MAD)",
        ["FR"] = "France (EUR)",
        ["US"] = "États-Unis (USD)"
    };

    public IDeviseStrategy Creer(string? pays) => pays switch
    {
        "FR" => new EurStrategy(),
        "US" => new UsdStrategy(),
        _ => new MadStrategy()
    };
}
