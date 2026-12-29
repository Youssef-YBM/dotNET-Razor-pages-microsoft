using System.ComponentModel.DataAnnotations;
using Ecommerce.Models;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Data;

// Le DbContext est le pont entre les classes C# et la base SQL Server (Entity Framework Core).
// Il est créé une fois par requête HTTP (Scoped) et partagé par le repository et CartService :
// cela permet à une transaction de couvrir plusieurs opérations.
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    // Un DbSet = une table que l'on peut interroger avec LINQ
    public DbSet<Produit> Produits => Set<Produit>();
    public DbSet<Panier> Paniers => Set<Panier>();
    public DbSet<LignePanier> LignesPanier => Set<LignePanier>();

    // Mapping objet-relationnel : classe -> table, propriété -> colonne
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Produit>(e =>
        {
            e.ToTable("Produits");                       // classe Produit -> table Produits
            e.HasKey(p => p.Id);                         // clé primaire
            e.Property(p => p.Nom).HasMaxLength(80).IsRequired();
            e.Property(p => p.Description).HasMaxLength(300).IsRequired();
            e.Property(p => p.Prix).HasColumnType("decimal(18, 2)");
            e.Property(p => p.Image).HasMaxLength(60).IsRequired().HasDefaultValue("produit.svg");
        });

        modelBuilder.Entity<Panier>(e =>
        {
            e.ToTable("Paniers");
            e.HasKey(p => p.Id);
            e.Property(p => p.SessionId).HasMaxLength(36).IsRequired();
            e.HasIndex(p => p.SessionId).IsUnique();     // un seul panier par session
            e.Property(p => p.Client).HasMaxLength(30);
            e.HasIndex(p => p.Client).IsUnique();         // un seul panier par client (null autorisé)
        });

        modelBuilder.Entity<LignePanier>(e =>
        {
            e.ToTable("LignesPanier");
            e.HasKey(l => l.Id);

            // Relation 1-N : un panier a plusieurs lignes (clé étrangère PanierId)
            e.HasOne(l => l.Panier).WithMany(p => p.Lignes).HasForeignKey(l => l.PanierId);

            // Relation 1-N : un produit apparaît dans plusieurs lignes (clé étrangère ProduitId)
            e.HasOne(l => l.Produit).WithMany().HasForeignKey(l => l.ProduitId);
        });

        // Produits de départ
        modelBuilder.Entity<Produit>().HasData(
            new Produit { Id = 1, Nom = "Clavier mécanique", Description = "Clavier rétroéclairé AZERTY.", Prix = 450m, Stock = 15, Image = "clavier.svg" },
            new Produit { Id = 2, Nom = "Souris sans fil", Description = "Souris optique Bluetooth.", Prix = 150m, Stock = 40, Image = "souris.svg" },
            new Produit { Id = 3, Nom = "Écran 24 pouces", Description = "Écran Full HD.", Prix = 1400m, Stock = 5, Image = "ecran.svg" },
            new Produit { Id = 4, Nom = "Casque audio", Description = "Casque avec micro intégré.", Prix = 300m, Stock = 0, Image = "casque.svg" });
    }

    // Bloque toute donnée invalide avant l'enregistrement
    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        Valider();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        Valider();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    // Vérifie les attributs de validation (Required, Range, IValidatableObject)
    // de toutes les entités ajoutées ou modifiées. Lève une exception si l'une est invalide.
    private void Valider()
    {
        var entrees = ChangeTracker.Entries()
            .Where(e => e.State is EntityState.Added or EntityState.Modified)
            .ToList();

        foreach (var entree in entrees)
        {
            // Le produit doit être chargé pour pouvoir vérifier le stock
            if (entree.Entity is LignePanier ligne && ligne.Produit == null)
            {
                ligne.Produit = Produits.Find(ligne.ProduitId);
            }

            Validator.ValidateObject(entree.Entity, new ValidationContext(entree.Entity), validateAllProperties: true);
        }
    }
}
