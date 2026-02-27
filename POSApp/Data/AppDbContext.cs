using Microsoft.EntityFrameworkCore;
using POSApp.Models;

namespace POSApp.Data;

public class AppDbContext : DbContext
{
    // Constructor requerido por IDbContextFactory
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Categoria>    Categorias    { get; set; }
    public DbSet<Producto>     Productos     { get; set; }
    public DbSet<Venta>        Ventas        { get; set; }
    public DbSet<DetalleVenta> DetallesVenta { get; set; }
    public DbSet<CorteCaja>    CortesCaja    { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Producto>(e =>
        {
            e.Property(p => p.Precio).HasColumnType("decimal(18,2)");
            e.Property(p => p.PrecioCompra).HasColumnType("decimal(18,2)");
            e.HasIndex(p => p.Codigo).IsUnique();
        });

        modelBuilder.Entity<Venta>(e =>
        {
            e.Property(v => v.Total).HasColumnType("decimal(18,2)");
            e.Property(v => v.Subtotal).HasColumnType("decimal(18,2)");
            e.Property(v => v.Impuesto).HasColumnType("decimal(18,2)");
            e.Property(v => v.Descuento).HasColumnType("decimal(18,2)");
            e.Property(v => v.Pagado).HasColumnType("decimal(18,2)");
            e.Ignore(v => v.Cambio);
        });

        modelBuilder.Entity<DetalleVenta>(e =>
        {
            e.Property(d => d.PrecioUnitario).HasColumnType("decimal(18,2)");
            e.Property(d => d.Descuento).HasColumnType("decimal(18,2)");
            e.Ignore(d => d.Subtotal);
        });
    }

    /// <summary>
    /// Inserta categorías por defecto si la tabla está vacía.
    /// Llamar una vez al arrancar la app, después de EnsureCreatedAsync().
    /// </summary>
    public async Task SeedAsync()
    {
        if (!await Categorias.AnyAsync())
        {
            Categorias.AddRange(
                new Categoria { Nombre = "General",   Descripcion = "Categoría general"   },
                new Categoria { Nombre = "Bebidas",   Descripcion = "Bebidas y refrescos" },
                new Categoria { Nombre = "Alimentos", Descripcion = "Alimentos y snacks"  }
            );
            await SaveChangesAsync();
        }
    }
}
