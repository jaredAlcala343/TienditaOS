using Microsoft.EntityFrameworkCore;
using POSApp.Data;
using POSApp.Models;

namespace POSApp.Services;

public class ProductoService
{
    private readonly IDbContextFactory<AppDbContext> _factory;
    public ProductoService(IDbContextFactory<AppDbContext> factory) => _factory = factory;

    // ── Productos ─────────────────────────────────────────────────────────────
    public async Task<List<Producto>> ObtenerTodosAsync(bool soloActivos = true)
    {
        await using var db = await _factory.CreateDbContextAsync();
        var q = db.Productos.Include(p => p.Categoria).AsQueryable();
        if (soloActivos) q = q.Where(p => p.Activo);
        return await q.OrderBy(p => p.Nombre).ToListAsync();
    }

    public async Task<Producto?> BuscarPorCodigoAsync(string codigo)
    {
        await using var db = await _factory.CreateDbContextAsync();
        return await db.Productos.Include(p => p.Categoria)
            .FirstOrDefaultAsync(p => p.Codigo == codigo && p.Activo);
    }

    public async Task<List<Producto>> BuscarAsync(string termino)
    {
        await using var db = await _factory.CreateDbContextAsync();
        return await db.Productos.Include(p => p.Categoria)
            .Where(p => p.Activo && (
                p.Nombre.Contains(termino) ||
                p.Codigo.Contains(termino) ||
                (p.Descripcion != null && p.Descripcion.Contains(termino))))
            .OrderBy(p => p.Nombre).ToListAsync();
    }

    public async Task<Producto> CrearAsync(Producto producto)
    {
        await using var db = await _factory.CreateDbContextAsync();
        db.Productos.Add(producto);
        await db.SaveChangesAsync();
        return producto;
    }

    public async Task ActualizarAsync(Producto producto)
    {
        await using var db = await _factory.CreateDbContextAsync();
        db.Productos.Update(producto);
        await db.SaveChangesAsync();
    }

    public async Task EliminarAsync(int id)
    {
        await using var db = await _factory.CreateDbContextAsync();
        var p = await db.Productos.FindAsync(id);
        if (p != null) { p.Activo = false; await db.SaveChangesAsync(); }
    }

    public async Task ActualizarStockAsync(int productoId, int cantidad)
    {
        await using var db = await _factory.CreateDbContextAsync();
        var p = await db.Productos.FindAsync(productoId);
        if (p != null) { p.Stock -= cantidad; await db.SaveChangesAsync(); }
    }

    // ── Categorías ────────────────────────────────────────────────────────────
    public async Task<List<Categoria>> ObtenerCategoriasAsync()
    {
        await using var db = await _factory.CreateDbContextAsync();
        return await db.Categorias.OrderBy(c => c.Nombre).ToListAsync();
    }

    public async Task<Categoria> CrearCategoriaAsync(string nombre, string descripcion = "")
    {
        await using var db = await _factory.CreateDbContextAsync();
        var cat = new Categoria { Nombre = nombre.Trim(), Descripcion = descripcion.Trim() };
        db.Categorias.Add(cat);
        await db.SaveChangesAsync();
        return cat;
    }

    public async Task ActualizarCategoriaAsync(int id, string nombre, string descripcion)
    {
        await using var db = await _factory.CreateDbContextAsync();
        var cat = await db.Categorias.FindAsync(id);
        if (cat != null)
        {
            cat.Nombre      = nombre.Trim();
            cat.Descripcion = descripcion.Trim();
            await db.SaveChangesAsync();
        }
    }

    public async Task EliminarCategoriaAsync(int id)
    {
        await using var db = await _factory.CreateDbContextAsync();
        bool tieneProductos = await db.Productos.AnyAsync(p => p.CategoriaId == id && p.Activo);
        if (tieneProductos)
            throw new InvalidOperationException(
                "No se puede eliminar: la categoría tiene productos asignados.");
        var cat = await db.Categorias.FindAsync(id);
        if (cat != null) { db.Categorias.Remove(cat); await db.SaveChangesAsync(); }
    }

    public string GenerarCodigo() => $"PROD{DateTime.Now:yyyyMMddHHmmss}";
}
