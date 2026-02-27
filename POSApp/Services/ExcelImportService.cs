using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using POSApp.Data;
using POSApp.Models;

namespace POSApp.Services;

public class ImportResult
{
    public int Importados   { get; set; }
    public int Actualizados { get; set; }
    public int Errores      { get; set; }
    public List<string> Mensajes { get; set; } = new();
}

public class ExcelImportService
{
    private readonly IDbContextFactory<AppDbContext> _factory;
    public ExcelImportService(IDbContextFactory<AppDbContext> factory) => _factory = factory;

    public async Task<ImportResult> ImportarProductosAsync(string filePath)
    {
        var result = new ImportResult();
        using var wb = new XLWorkbook(filePath);
        var ws = wb.Worksheets.First();

        var headers = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var cell in ws.Row(1).CellsUsed())
            headers[cell.Value.ToString().Trim()] = cell.Address.ColumnNumber;

        List<Categoria> categorias;
        await using (var db = await _factory.CreateDbContextAsync())
            categorias = await db.Categorias.OrderBy(c => c.Nombre).ToListAsync();

        int lastRow = ws.LastRowUsed()?.RowNumber() ?? 1;
        for (int row = 2; row <= lastRow; row++)
        {
            try
            {
                string G(string col) =>
                    headers.TryGetValue(col, out int c) ? ws.Cell(row, c).Value.ToString().Trim() : "";

                var nombre = G("Nombre");
                if (string.IsNullOrWhiteSpace(nombre)) continue;

                var codigo = G("Codigo");
                decimal.TryParse(G("Precio"),       System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.InvariantCulture, out decimal precio);
                decimal.TryParse(G("PrecioCompra"), System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.InvariantCulture, out decimal precioCompra);
                int.TryParse(G("Stock"),       out int stock);
                int.TryParse(G("StockMinimo"), out int stockMin);
                if (stockMin == 0) stockMin = 5;

                var cat = categorias.FirstOrDefault(c => c.Nombre.Equals(G("Categoria"),
                    StringComparison.OrdinalIgnoreCase)) ?? categorias.First();

                await using var db = await _factory.CreateDbContextAsync();
                var existente = string.IsNullOrWhiteSpace(codigo) ? null
                    : await db.Productos.FirstOrDefaultAsync(p => p.Codigo == codigo);

                if (existente != null)
                {
                    existente.Nombre = nombre; existente.Precio = precio;
                    existente.PrecioCompra = precioCompra; existente.Stock = stock;
                    existente.StockMinimo  = stockMin; existente.CategoriaId = cat.Id;
                    existente.Activo = true;
                    await db.SaveChangesAsync();
                    result.Actualizados++;
                }
                else
                {
                    if (string.IsNullOrWhiteSpace(codigo))
                        codigo = $"PROD{DateTime.Now:yyyyMMddHHmmss}{row}";
                    db.Productos.Add(new Producto
                    {
                        Codigo = codigo, Nombre = nombre, Descripcion = G("Descripcion"),
                        Precio = precio, PrecioCompra = precioCompra, Stock = stock,
                        StockMinimo = stockMin, CategoriaId = cat.Id
                    });
                    await db.SaveChangesAsync();
                    result.Importados++;
                }
            }
            catch (Exception ex) { result.Errores++; result.Mensajes.Add($"Fila {row}: {ex.Message}"); }
        }
        return result;
    }

    public void GenerarPlantilla(string filePath)
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("Productos");
        string[] cols = ["Codigo","Nombre","Descripcion","Precio","PrecioCompra","Stock","StockMinimo","Categoria"];
        for (int i = 0; i < cols.Length; i++)
        {
            var c = ws.Cell(1, i+1);
            c.Value = cols[i]; c.Style.Font.Bold = true;
            c.Style.Fill.BackgroundColor = XLColor.FromHtml("#0F3460");
            c.Style.Font.FontColor = XLColor.White;
        }
        ws.Cell(2,1).Value="PROD001"; ws.Cell(2,2).Value="Producto Ejemplo";
        ws.Cell(2,3).Value="Descripción"; ws.Cell(2,4).Value=99.99; ws.Cell(2,5).Value=50.00;
        ws.Cell(2,6).Value=100; ws.Cell(2,7).Value=5; ws.Cell(2,8).Value="General";
        ws.Columns().AdjustToContents();
        wb.SaveAs(filePath);
    }
}
