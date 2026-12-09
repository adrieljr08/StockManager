using Microsoft.EntityFrameworkCore;
using StockManager.Web.Models;

namespace StockManager.Web.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<Producto> Productos => Set<Producto>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Categoria>(entity =>
        {
            entity.Property(c => c.Nombre).IsRequired().HasMaxLength(100)
                .UseCollation("Modern_Spanish_CI_AS");
            entity.Property(c => c.Descripcion).HasMaxLength(500);
            entity.HasIndex(c => c.Nombre).IsUnique();
        });

        modelBuilder.Entity<Producto>(entity =>
        {
            entity.Property(p => p.Codigo).IsRequired().HasMaxLength(40)
                .UseCollation("Modern_Spanish_CI_AS");
            entity.Property(p => p.Nombre).IsRequired().HasMaxLength(150);
            entity.Property(p => p.Descripcion).HasMaxLength(500);
            entity.Property(p => p.Precio).HasPrecision(18, 2);
            entity.HasIndex(p => p.Codigo).IsUnique();
            entity.HasOne(p => p.Categoria).WithMany(c => c.Productos)
                .HasForeignKey(p => p.CategoriaId).OnDelete(DeleteBehavior.Restrict);

            entity.ToTable("Productos", table =>
            {
                table.HasCheckConstraint("CK_Productos_Precio", "[Precio] > 0");
                table.HasCheckConstraint("CK_Productos_Cantidad", "[Cantidad] >= 0");
                table.HasCheckConstraint("CK_Productos_StockMinimo", "[StockMinimo] >= 0");
            });
        });
    }
}
