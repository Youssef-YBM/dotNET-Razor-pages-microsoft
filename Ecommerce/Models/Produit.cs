using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Ecommerce.Models;

// Un produit du catalogue (table Produits).
// Les attributs [Required], [Range]... valident les données : formulaire ET base de données.
public class Produit
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le nom est obligatoire.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "Le nom doit contenir entre 2 et 80 caractères.")]
    public string Nom { get; set; } = string.Empty;

    [Required(ErrorMessage = "La description est obligatoire.")]
    [StringLength(300, ErrorMessage = "300 caractères au maximum.")]
    public string Description { get; set; } = string.Empty;

    // Prix de référence en dirhams (MAD)
    [Display(Name = "Prix (MAD)")]
    [Range(1, 1000000, ErrorMessage = "Le prix doit être compris entre 1 et 1 000 000.")]
    [Column(TypeName = "decimal(18, 2)")]
    public decimal Prix { get; set; }

    [Range(0, 100000, ErrorMessage = "Le stock doit être compris entre 0 et 100 000.")]
    // Quantité disponible : elle diminue à chaque commande validée
    public int Stock { get; set; }

    // Nom du fichier dans wwwroot/images
    [AllowedValues("produit.svg", "clavier.svg", "souris.svg", "ecran.svg", "casque.svg", "webcam.svg",
        ErrorMessage = "Image inconnue.")]
    [StringLength(60)]
    public string Image { get; set; } = "produit.svg";
}
