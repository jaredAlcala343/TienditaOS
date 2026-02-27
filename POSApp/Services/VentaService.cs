using Microsoft.EntityFrameworkCore;
using POSApp.Data;
using POSApp.Models;

namespace POSApp.Services;

public class VentaService
{
    private readonly IDbContextFactory<AppDbContext> _factory;
    private readonly ProductoService _productoService;
    private const decimal IVA = 0.16m;

    public VentaService(IDbContextFactory<AppDbContext> factory, ProductoService productoService)
    { _factory = factory; _productoService = productoService; }

    public async Task<Venta> ProcesarVentaAsync(
        List<DetalleVenta> detalles, MetodoPago metodoPago, decimal pagado, string cajero = "Admin")
    {
        var subtotal = detalles.Sum(d => d.PrecioUnitario * d.Cantidad - d.Descuento);
        var impuesto = subtotal * IVA;

        var venta = new Venta
        {
            NumeroTicket = $"TKT-{DateTime.Now:yyyyMMdd}-{new Random().Next(1000,9999)}",
            Subtotal = subtotal, Impuesto = impuesto, Total = subtotal + impuesto,
            Pagado = pagado, MetodoPago = metodoPago,
            Estado = EstadoVenta.Completada, Cajero = cajero, Fecha = DateTime.Now
        };

        foreach (var d in detalles)
        {
            // Guardar el nombre antes de limpiar la referencia
            var nombreProducto = d.Producto?.Nombre ?? "Producto";

            // Crear detalle limpio — SIN navigation properties para que EF no
            // intente re-insertar el Producto (que viene de otro contexto)
            venta.Detalles.Add(new DetalleVenta
            {
                ProductoId     = d.ProductoId,
                NombreProducto = nombreProducto,
                PrecioUnitario = d.PrecioUnitario,
                Cantidad       = d.Cantidad,
                Descuento      = d.Descuento
            });
        }

        await using var db = await _factory.CreateDbContextAsync();
        db.Ventas.Add(venta);
        await db.SaveChangesAsync();

        // Actualizar stock después de guardar la venta
        foreach (var d in detalles)
            await _productoService.ActualizarStockAsync(d.ProductoId, d.Cantidad);

        return venta;
    }

    public async Task CancelarVentaAsync(int ventaId)
    {
        await using var db = await _factory.CreateDbContextAsync();
        var venta = await db.Ventas.Include(v => v.Detalles).FirstOrDefaultAsync(v => v.Id == ventaId);
        if (venta == null) return;
        venta.Estado = EstadoVenta.Cancelada;
        foreach (var d in venta.Detalles)
            await _productoService.ActualizarStockAsync(d.ProductoId, -d.Cantidad);
        await db.SaveChangesAsync();
    }

    public async Task<List<Venta>> ObtenerVentasDelDiaAsync(DateTime? fecha = null)
    {
        var dia = fecha?.Date ?? DateTime.Today;
        await using var db = await _factory.CreateDbContextAsync();
        return await db.Ventas.Include(v => v.Detalles)
            .Where(v => v.Fecha.Date == dia && v.Estado == EstadoVenta.Completada)
            .OrderByDescending(v => v.Fecha).ToListAsync();
    }

    public async Task<List<Venta>> ObtenerVentasPorRangoAsync(DateTime inicio, DateTime fin)
    {
        await using var db = await _factory.CreateDbContextAsync();
        return await db.Ventas.Include(v => v.Detalles).ThenInclude(d => d.Producto)
            .Where(v => v.Fecha >= inicio && v.Fecha <= fin && v.Estado == EstadoVenta.Completada)
            .OrderByDescending(v => v.Fecha).ToListAsync();
    }

    public async Task<CorteCaja> GenerarCorteAsync(decimal fondoInicial, string cajero = "Admin")
    {
        var ventasHoy = await ObtenerVentasDelDiaAsync();
        var corte = new CorteCaja
        {
            FechaInicio        = DateTime.Today, FechaFin = DateTime.Now,
            FondoInicial       = fondoInicial,
            TotalEfectivo      = ventasHoy.Where(v => v.MetodoPago == MetodoPago.Efectivo).Sum(v => v.Total),
            TotalTarjeta       = ventasHoy.Where(v => v.MetodoPago == MetodoPago.Tarjeta).Sum(v => v.Total),
            TotalTransferencia = ventasHoy.Where(v => v.MetodoPago == MetodoPago.Transferencia).Sum(v => v.Total),
            TotalVentas        = ventasHoy.Sum(v => v.Total),
            NumeroVentas       = ventasHoy.Count, Cajero = cajero
        };
        await using var db = await _factory.CreateDbContextAsync();
        db.CortesCaja.Add(corte);
        await db.SaveChangesAsync();
        return corte;
    }
}
