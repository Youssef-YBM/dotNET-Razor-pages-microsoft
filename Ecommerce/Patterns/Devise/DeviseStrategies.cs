namespace Ecommerce.Patterns.Devise;

// Stratégie « dirham » : devise de référence des prix en base (taux 1)
public class MadStrategy : IDeviseStrategy
{
    public string Code => "MAD";
    public decimal TauxEnMad => 1m;
    public string Formater(decimal montant) => $"{montant:N2} DH";
}

// Stratégie « euro » : 1 EUR = 10,80 MAD (taux fixe indicatif)
public class EurStrategy : IDeviseStrategy
{
    public string Code => "EUR";
    public decimal TauxEnMad => 10.80m;
    public string Formater(decimal montant) => $"{montant:N2} €";
}

// Stratégie « dollar » : 1 USD = 10,00 MAD (taux fixe indicatif)
public class UsdStrategy : IDeviseStrategy
{
    public string Code => "USD";
    public decimal TauxEnMad => 10.00m;
    public string Formater(decimal montant) => $"${montant:N2}";
}
