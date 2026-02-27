using System.Collections.ObjectModel;
using System.Windows;
using Microsoft.Win32;
using POSApp.Helpers;
using POSApp.Models;
using POSApp.Services;

namespace POSApp.ViewModels;

public class InventarioViewModel : BaseViewModel
{
    private readonly ProductoService  _productoService;
    private readonly ExcelImportService _excelService;

    // ── Colecciones ───────────────────────────────────────────────────────────
    public ObservableCollection<Producto>  Productos  { get; } = new();
    public ObservableCollection<Categoria> Categorias { get; } = new();

    // ── Producto seleccionado ─────────────────────────────────────────────────
    private Producto? _productoSeleccionado;
    public Producto? ProductoSeleccionado
    {
        get => _productoSeleccionado;
        set { if (SetProperty(ref _productoSeleccionado, value) && value != null) CargarEdicion(value); }
    }

    // ── Campos formulario producto ────────────────────────────────────────────
    private string _codigo = ""; public string Codigo { get => _codigo; set => SetProperty(ref _codigo, value); }
    private string _nombre = ""; public string Nombre { get => _nombre; set => SetProperty(ref _nombre, value); }
    private string _descripcion = ""; public string Descripcion { get => _descripcion; set => SetProperty(ref _descripcion, value); }
    private decimal _precio; public decimal Precio { get => _precio; set => SetProperty(ref _precio, value); }
    private decimal _precioCompra; public decimal PrecioCompra { get => _precioCompra; set => SetProperty(ref _precioCompra, value); }
    private int _stock; public int Stock { get => _stock; set => SetProperty(ref _stock, value); }
    private int _stockMinimo = 5; public int StockMinimo { get => _stockMinimo; set => SetProperty(ref _stockMinimo, value); }
    private Categoria? _categoriaSeleccionada; public Categoria? CategoriaSeleccionada { get => _categoriaSeleccionada; set => SetProperty(ref _categoriaSeleccionada, value); }

    private string _busqueda = "";
    public string Busqueda { get => _busqueda; set { SetProperty(ref _busqueda, value); _ = BuscarAsync(); } }

    // ── Panel categorías ──────────────────────────────────────────────────────
    private bool _mostrarCategorias;
    public bool MostrarCategorias { get => _mostrarCategorias; set => SetProperty(ref _mostrarCategorias, value); }

    private int _categoriaEditarId;
    private string _nombreCategoria = ""; public string NombreCategoria { get => _nombreCategoria; set => SetProperty(ref _nombreCategoria, value); }
    private string _descCategoria   = ""; public string DescCategoria   { get => _descCategoria;   set => SetProperty(ref _descCategoria,   value); }

    private Categoria? _categoriaEditarItem;
    public Categoria? CategoriaEditarItem
    {
        get => _categoriaEditarItem;
        set
        {
            SetProperty(ref _categoriaEditarItem, value);
            if (value != null) { _categoriaEditarId = value.Id; NombreCategoria = value.Nombre; DescCategoria = value.Descripcion ?? ""; }
        }
    }

    // ── Comandos producto ─────────────────────────────────────────────────────
    public RelayCommand NuevoProductoCommand      { get; }
    public RelayCommand GuardarCommand            { get; }
    public RelayCommand EliminarCommand           { get; }
    public RelayCommand CancelarCommand           { get; }
    public RelayCommand GenerarCodigoCommand      { get; }
    public RelayCommand ImportarExcelCommand      { get; }
    public RelayCommand DescargarPlantillaCommand { get; }

    // ── Comandos categorías ───────────────────────────────────────────────────
    public RelayCommand AbrirCategoriasCommand              { get; }
    public RelayCommand NuevaCategoriaCommand               { get; }
    public RelayCommand GuardarCategoriaCommand             { get; }
    public RelayCommand EliminarCategoriaCommand            { get; }
    public RelayCommand CerrarCategoriasCommand             { get; }
    public RelayCommand<Categoria> SeleccionarCatEditCommand { get; }

    public InventarioViewModel(ProductoService ps, ExcelImportService es)
    {
        _productoService = ps; _excelService = es;

        NuevoProductoCommand      = new RelayCommand(NuevoProducto);
        GuardarCommand            = new RelayCommand(async () => await GuardarAsync());
        EliminarCommand           = new RelayCommand(async () => await EliminarAsync(), () => ProductoSeleccionado != null);
        CancelarCommand           = new RelayCommand(LimpiarFormulario);
        GenerarCodigoCommand      = new RelayCommand(() => Codigo = _productoService.GenerarCodigo());
        ImportarExcelCommand      = new RelayCommand(async () => await ImportarExcelAsync());
        DescargarPlantillaCommand = new RelayCommand(DescargarPlantilla);

        AbrirCategoriasCommand   = new RelayCommand(() => { MostrarCategorias = true; LimpiarFormCat(); });
        NuevaCategoriaCommand    = new RelayCommand(() => { CategoriaEditarItem = null; LimpiarFormCat(); });
        GuardarCategoriaCommand  = new RelayCommand(async () => await GuardarCategoriaAsync());
        EliminarCategoriaCommand = new RelayCommand(async () => await EliminarCategoriaAsync(), () => CategoriaEditarItem != null);
        CerrarCategoriasCommand  = new RelayCommand(() => { MostrarCategorias = false; _ = CargarAsync(); });
        SeleccionarCatEditCommand = new RelayCommand<Categoria>(c => { if (c != null) CategoriaEditarItem = c; });

        _ = CargarAsync();
    }

    public async Task CargarAsync()
    {
        IsLoading = true;
        try
        {
            var productos = await _productoService.ObtenerTodosAsync();
            Productos.Clear(); foreach (var p in productos) Productos.Add(p);

            var cats = await _productoService.ObtenerCategoriasAsync();
            Categorias.Clear(); foreach (var c in cats) Categorias.Add(c);

            if (CategoriaSeleccionada == null && Categorias.Any())
                CategoriaSeleccionada = Categorias.First();
        }
        finally { IsLoading = false; }
    }

    private async Task BuscarAsync()
    {
        if (string.IsNullOrWhiteSpace(Busqueda)) { await CargarAsync(); return; }
        var r = await _productoService.BuscarAsync(Busqueda);
        Productos.Clear(); foreach (var p in r) Productos.Add(p);
    }

    private void NuevoProducto()
    {
        _productoSeleccionado = null;
        LimpiarFormulario(); Codigo = _productoService.GenerarCodigo();
        if (CategoriaSeleccionada == null && Categorias.Any())
            CategoriaSeleccionada = Categorias.First();
    }

    private void CargarEdicion(Producto p)
    {
        Codigo = p.Codigo; Nombre = p.Nombre; Descripcion = p.Descripcion ?? "";
        Precio = p.Precio; PrecioCompra = p.PrecioCompra;
        Stock = p.Stock; StockMinimo = p.StockMinimo;
        CategoriaSeleccionada = Categorias.FirstOrDefault(c => c.Id == p.CategoriaId);
    }

    private async Task GuardarAsync()
    {
        if (string.IsNullOrWhiteSpace(Nombre) || Precio <= 0)
        { MessageBox.Show("Nombre y Precio son obligatorios.", "Validación", MessageBoxButton.OK, MessageBoxImage.Warning); return; }

        if (CategoriaSeleccionada == null)
        {
            if (!Categorias.Any())
            {
                var r = MessageBox.Show("No hay categorías.\n¿Crear una ahora?", "Sin categorías", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (r == MessageBoxResult.Yes) MostrarCategorias = true;
                return;
            }
            MessageBox.Show("Selecciona una categoría.", "Validación", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        IsLoading = true;
        try
        {
            if (ProductoSeleccionado == null)
            {
                await _productoService.CrearAsync(new Producto
                {
                    Codigo = Codigo, Nombre = Nombre, Descripcion = Descripcion,
                    Precio = Precio, PrecioCompra = PrecioCompra,
                    Stock = Stock, StockMinimo = StockMinimo,
                    CategoriaId = CategoriaSeleccionada.Id
                });
                StatusMessage = "✅ Producto creado.";
            }
            else
            {
                ProductoSeleccionado.Codigo = Codigo; ProductoSeleccionado.Nombre = Nombre;
                ProductoSeleccionado.Descripcion = Descripcion; ProductoSeleccionado.Precio = Precio;
                ProductoSeleccionado.PrecioCompra = PrecioCompra; ProductoSeleccionado.Stock = Stock;
                ProductoSeleccionado.StockMinimo = StockMinimo;
                ProductoSeleccionado.CategoriaId = CategoriaSeleccionada.Id;
                await _productoService.ActualizarAsync(ProductoSeleccionado);
                StatusMessage = "✅ Producto actualizado.";
            }
            await CargarAsync(); LimpiarFormulario();
        }
        catch (Exception ex) { MessageBox.Show($"Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error); }
        finally { IsLoading = false; }
    }

    private async Task EliminarAsync()
    {
        if (ProductoSeleccionado == null) return;
        if (MessageBox.Show($"¿Desactivar '{ProductoSeleccionado.Nombre}'?", "Confirmar",
            MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        await _productoService.EliminarAsync(ProductoSeleccionado.Id);
        await CargarAsync(); LimpiarFormulario();
        StatusMessage = "✅ Producto desactivado.";
    }

    private void LimpiarFormulario()
    {
        _productoSeleccionado = null;
        Codigo = ""; Nombre = ""; Descripcion = "";
        Precio = 0; PrecioCompra = 0; Stock = 0; StockMinimo = 5;
        if (Categorias.Any() && CategoriaSeleccionada == null)
            CategoriaSeleccionada = Categorias.First();
    }

    // ── Categorías ────────────────────────────────────────────────────────────
    private async Task GuardarCategoriaAsync()
    {
        if (string.IsNullOrWhiteSpace(NombreCategoria))
        { MessageBox.Show("El nombre es obligatorio.", "Validación", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
        try
        {
            if (CategoriaEditarItem == null)
                await _productoService.CrearCategoriaAsync(NombreCategoria, DescCategoria);
            else
                await _productoService.ActualizarCategoriaAsync(_categoriaEditarId, NombreCategoria, DescCategoria);

            var cats = await _productoService.ObtenerCategoriasAsync();
            Categorias.Clear(); foreach (var c in cats) Categorias.Add(c);
            StatusMessage = "✅ Categoría guardada.";
            LimpiarFormCat();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private async Task EliminarCategoriaAsync()
    {
        if (CategoriaEditarItem == null) return;
        if (MessageBox.Show($"¿Eliminar '{CategoriaEditarItem.Nombre}'?", "Confirmar",
            MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        try
        {
            await _productoService.EliminarCategoriaAsync(_categoriaEditarId);
            var cats = await _productoService.ObtenerCategoriasAsync();
            Categorias.Clear(); foreach (var c in cats) Categorias.Add(c);
            LimpiarFormCat(); StatusMessage = "✅ Categoría eliminada.";
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "No se puede eliminar", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    private void LimpiarFormCat() { CategoriaEditarItem = null; _categoriaEditarId = 0; NombreCategoria = ""; DescCategoria = ""; }

    // ── Excel ─────────────────────────────────────────────────────────────────
    private async Task ImportarExcelAsync()
    {
        var dlg = new OpenFileDialog { Title = "Seleccionar Excel", Filter = "Excel (*.xlsx)|*.xlsx" };
        if (dlg.ShowDialog() != true) return;
        IsLoading = true; StatusMessage = "📥 Importando...";
        try
        {
            var r = await _excelService.ImportarProductosAsync(dlg.FileName);
            await CargarAsync();
            var msg = $"✅ Nuevos: {r.Importados} | Actualizados: {r.Actualizados} | Errores: {r.Errores}";
            if (r.Mensajes.Any()) msg += "\n\n" + string.Join("\n", r.Mensajes.Take(5));
            MessageBox.Show(msg, "Importación", MessageBoxButton.OK,
                r.Errores > 0 ? MessageBoxImage.Warning : MessageBoxImage.Information);
            StatusMessage = msg;
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error); StatusMessage = "❌ Error."; }
        finally { IsLoading = false; }
    }

    private void DescargarPlantilla()
    {
        var dlg = new SaveFileDialog { Title = "Guardar plantilla", FileName = "Plantilla_Productos.xlsx", Filter = "Excel (*.xlsx)|*.xlsx" };
        if (dlg.ShowDialog() != true) return;
        try { _excelService.GenerarPlantilla(dlg.FileName); StatusMessage = "✅ Plantilla guardada."; }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error); }
    }
}
