namespace Ecommerce.Patterns.Devise;

public class MadStrategy : IDeviseStrategy
{
    public string Code => "MAD";
    public decimal TauxEnMad => 1m;
    public string Formater(decimal montant) => $"{montant:N2} DH";
}

public class EurStrategy : IDeviseStrategy
{
    public string Code => "EUR";
    public decimal TauxEnMad => 10.80m;
    public string Formater(decimal montant) => $"{montant:N2} €";
}

public class UsdStrategy : IDeviseStrategy
{
    public string Code => "USD";
    public decimal TauxEnMad => 10.00m;
    public string Formater(decimal montant) => $"${montant:N2}";
}
