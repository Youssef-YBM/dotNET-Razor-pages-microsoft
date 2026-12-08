namespace Ecommerce.Patterns.Devise;

// Pattern Strategy : une façon de convertir et d'afficher les prix par devise.
// Les prix sont enregistrés en MAD ; les taux sont fixes et indicatifs.
public interface IDeviseStrategy
{
    string Code { get; }
    decimal TauxEnMad { get; } // valeur d'une unité de la devise en MAD

    decimal Convertir(decimal montantMad) => Math.Round(montantMad / TauxEnMad, 2);
    decimal VersMad(decimal montant) => montant * TauxEnMad;
    string Formater(decimal montant);
}
