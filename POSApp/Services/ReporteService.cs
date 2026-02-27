using Microsoft.EntityFrameworkCore;
using POSApp.Data;
using POSApp.Models;

namespace POSApp.Services;

public class ResumenReporte
{
    public decimal TotalVentas   { get; set; }
    public int     NumeroVentas  { get; set; }
    public decimal TicketPromedio => NumeroVentas > 0 ? TotalVentas / NumeroVentas : 0;
    public List<VentaPorDia>    VentasPorDia    { get; set; } = new();
    public List<ProductoTop>    ProductosTop    { get; set; } = new();
    public List<VentaPorMetodo> VentasPorMetodo { get; set; } = new();
}

public class VentaPorDia    { public DateTime Fecha { get; set; } public decimal Total { get; set; } public int Cantidad { get; set; } }
public class ProductoTop    { public string Nombre { get; set; } = ""; public int CantidadVendida { get; set; } public decimal TotalGenerado { get; set; } }
public class VentaPorMetodo { public string Metodo { get; set; } = ""; public decimal Total { get; set; } public int Cantidad { get; set; } }

public class ReporteService
{
    private readonly IDbContextFactory<AppDbContext> _factory;
    public ReporteService(IDbContextFactory<AppDbContext> factory) => _factory = factory;

    public async Task<ResumenReporte> ObtenerResumenAsync(DateTime inicio, DateTime fin)
    {
        await using var db = await _factory.CreateDbContextAsync();

        // Traer a memoria para evitar NotSupportedException con SQLite
        // (.Date, .ToString(), enums, etc. no son traducibles por EF Core/SQLite)
        var inicioUtc = inicio.Date;
        var finUtc    = fin.Date.AddDays(1).AddTicks(-1);

        var ventas = await db.Ventas
            .Include(v => v.Detalles)
            .Where(v => v.Estado == EstadoVenta.Completada)
            .ToListAsync();                          // ← a memoria

        // Filtrar por fecha en C# (no en SQL)
        ventas = ventas
            .Where(v => v.Fecha >= inicioUtc && v.Fecha <= finUtc)
            .ToList();

        // Detalles de esas ventas (ya en memoria)
        var detalles = ventas.SelectMany(v => v.Detalles).ToList();

        // Top productos
        var productosTop = detalles
            .GroupBy(d => new { d.ProductoId, d.NombreProducto })
            .Select(g => new ProductoTop
            {
                Nombre          = g.Key.NombreProducto,
                CantidadVendida = g.Sum(d => d.Cantidad),
                TotalGenerado   = g.Sum(d => d.PrecioUnitario * d.Cantidad)
            })
            .OrderByDescending(p => p.CantidadVendida)
            .Take(10)
            .ToList();

        // Ventas por día
        var ventasPorDia = ventas
            .GroupBy(v => v.Fecha.Date)
            .Select(g => new VentaPorDia
            {
                Fecha    = g.Key,
                Total    = g.Sum(v => v.Total),
                Cantidad = g.Count()
            })
            .OrderBy(v => v.Fecha)
            .ToList();

        // Ventas por método de pago
        var ventasPorMetodo = ventas
            .GroupBy(v => v.MetodoPago)
            .Select(g => new VentaPorMetodo
            {
                Metodo   = g.Key.ToString(),
                Total    = g.Sum(v => v.Total),
                Cantidad = g.Count()
            })
            .ToList();

        return new ResumenReporte
        {
            TotalVentas     = ventas.Sum(v => v.Total),
            NumeroVentas    = ventas.Count,
            VentasPorDia    = ventasPorDia,
            ProductosTop    = productosTop,
            VentasPorMetodo = ventasPorMetodo
        };
    }

    public async Task<List<CorteCaja>> ObtenerCortesCajaAsync(DateTime inicio, DateTime fin)
    {
        await using var db = await _factory.CreateDbContextAsync();

        // Traer a memoria y filtrar en C# para evitar problemas con fechas en SQLite
        var todos = await db.CortesCaja
            .OrderByDescending(c => c.FechaFin)
            .ToListAsync();

        return todos
            .Where(c => c.FechaFin >= inicio && c.FechaFin <= fin.AddDays(1))
            .ToList();
    }
}
