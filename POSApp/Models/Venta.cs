namespace POSApp.Models;
public enum MetodoPago  { Efectivo, Tarjeta, Transferencia }
public enum EstadoVenta { Completada, Cancelada, Pendiente  }

public class Venta
{
    public int    Id           { get; set; }
    public string NumeroTicket { get; set; } = string.Empty;
    public DateTime Fecha      { get; set; } = DateTime.Now;
    public decimal Subtotal    { get; set; }
    public decimal Descuento   { get; set; }
    public decimal Impuesto    { get; set; }
    public decimal Total       { get; set; }
    public decimal Pagado      { get; set; }
    public decimal Cambio      => Pagado - Total;
    public MetodoPago  MetodoPago { get; set; } = MetodoPago.Efectivo;
    public EstadoVenta Estado   { get; set; } = EstadoVenta.Completada;
    public string? Notas        { get; set; }
    public string? Cajero       { get; set; }
    public ICollection<DetalleVenta> Detalles { get; set; } = new List<DetalleVenta>();
}

public class DetalleVenta
{
    public int    Id              { get; set; }
    public int    VentaId         { get; set; }
    public Venta? Venta           { get; set; }
    public int    ProductoId      { get; set; }
    public Producto? Producto     { get; set; }
    public string NombreProducto  { get; set; } = string.Empty;
    public decimal PrecioUnitario { get; set; }
    public int    Cantidad        { get; set; }
    public decimal Descuento      { get; set; }
    public decimal Subtotal       => (PrecioUnitario * Cantidad) - Descuento;
}
