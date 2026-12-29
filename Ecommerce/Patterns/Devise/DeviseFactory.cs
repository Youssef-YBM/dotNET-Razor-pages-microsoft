namespace Ecommerce.Patterns.Devise;

// Pattern Factory : choisit la stratégie selon le pays
public class DeviseFactory
{
    // Pays proposés dans la liste déroulante de la page d'accueil
    public static readonly IReadOnlyDictionary<string, string> Pays = new Dictionary<string, string>
    {
        ["MA"] = "Maroc (MAD)",
        ["FR"] = "France (EUR)",
        ["US"] = "États-Unis (USD)"
    };

    // Retourne la stratégie du pays ; par défaut le dirham
    public IDeviseStrategy Creer(string? pays) => pays switch
    {
        "FR" => new EurStrategy(),
        "US" => new UsdStrategy(),
        _ => new MadStrategy()
    };
}
