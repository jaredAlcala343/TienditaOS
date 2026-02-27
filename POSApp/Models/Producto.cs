namespace POSApp.Models;
public class Producto
{
    public int     Id           { get; set; }
    public string  Codigo       { get; set; } = string.Empty;
    public string  Nombre       { get; set; } = string.Empty;
    public string? Descripcion  { get; set; }
    public decimal Precio       { get; set; }
    public decimal PrecioCompra { get; set; }
    public int     Stock        { get; set; }
    public int     StockMinimo  { get; set; } = 5;
    public bool    Activo       { get; set; } = true;
    public DateTime FechaCreacion { get; set; } = DateTime.Now;
    public int     CategoriaId  { get; set; }
    public Categoria? Categoria { get; set; }
    public bool StockBajo => Stock <= StockMinimo;
}
