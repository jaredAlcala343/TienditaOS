using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using POSApp.Helpers;
using POSApp.Models;
using POSApp.Services;

namespace POSApp.ViewModels;

public class CarritoItem : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    public Producto Producto { get; set; } = null!;
    public string Nombre => Producto.Nombre;
    public decimal PrecioUnitario => Producto.Precio;

    private int _cantidad = 1;
    public int Cantidad
    {
        get => _cantidad;
        set { _cantidad = Math.Max(1, value); OnPropertyChanged(); OnPropertyChanged(nameof(Subtotal)); }
    }

    private decimal _descuento;
    public decimal Descuento
    {
        get => _descuento;
        set { _descuento = Math.Max(0, value); OnPropertyChanged(); OnPropertyChanged(nameof(Subtotal)); }
    }

    public decimal Subtotal => (PrecioUnitario * Cantidad) - Descuento;
}

public class VentaViewModel : BaseViewModel
{
    private readonly ProductoService _productoService;
    private readonly VentaService _ventaService;
    private readonly PrintService _printService;

    public ObservableCollection<CarritoItem> Carrito { get; } = new();
    public ObservableCollection<Producto> ProductosFiltrados { get; } = new();

    private string _busqueda = string.Empty;
    public string Busqueda
    {
        get => _busqueda;
        set { SetProperty(ref _busqueda, value); _ = BuscarProductosAsync(); }
    }

    private decimal _pagado;
    public decimal Pagado
    {
        get => _pagado;
        set { SetProperty(ref _pagado, value); OnPropertyChanged(nameof(Cambio)); OnPropertyChanged(nameof(PuedeCobrar)); }
    }

    // Propiedad string para el TextBox de pago — evita FormatException con campo vacío
    public string PagadoTexto
    {
        get => _pagado == 0 ? string.Empty : _pagado.ToString("F2");
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                Pagado = 0;
            else if (decimal.TryParse(value, System.Globalization.NumberStyles.Any,
                         System.Globalization.CultureInfo.InvariantCulture, out var result))
                Pagado = result;
            else if (decimal.TryParse(value, out var result2))
                Pagado = result2;
            OnPropertyChanged();
        }
    }

    private MetodoPago _metodoPago = MetodoPago.Efectivo;
    public MetodoPago MetodoPago
    {
        get => _metodoPago;
        set => SetProperty(ref _metodoPago, value);
    }

    public Array MetodosPago => Enum.GetValues(typeof(MetodoPago));

    public decimal Subtotal => Carrito.Sum(i => i.Subtotal);
    public decimal Impuesto => Subtotal * 0.16m;
    public decimal Total => Subtotal + Impuesto;
    public decimal Cambio => Pagado - Total;
    public bool PuedeCobrar => Carrito.Any() && Pagado >= Total;
    public bool CarritoVacio => !Carrito.Any();

    private Venta? _ultimaVenta;
    public Venta? UltimaVenta { get => _ultimaVenta; set => SetProperty(ref _ultimaVenta, value); }

    public RelayCommand<Producto> AgregarAlCarritoCommand { get; }
    public RelayCommand<CarritoItem> QuitarDelCarritoCommand { get; }
    public RelayCommand<CarritoItem> AumentarCantidadCommand { get; }
    public RelayCommand<CarritoItem> DisminuirCantidadCommand { get; }
    public RelayCommand CobrarCommand { get; }
    public RelayCommand LimpiarCarritoCommand { get; }

    public VentaViewModel(ProductoService productoService, VentaService ventaService, PrintService printService)
    {
        _productoService = productoService;
        _ventaService = ventaService;
        _printService = printService;

        AgregarAlCarritoCommand = new RelayCommand<Producto>(AgregarProducto);
        QuitarDelCarritoCommand = new RelayCommand<CarritoItem>(QuitarDelCarrito);
        AumentarCantidadCommand = new RelayCommand<CarritoItem>(item => { if (item != null) item.Cantidad++; ActualizarTotales(); });
        DisminuirCantidadCommand = new RelayCommand<CarritoItem>(item => { if (item != null) item.Cantidad--; ActualizarTotales(); });
        CobrarCommand = new RelayCommand(async () => await CobrarAsync(), () => PuedeCobrar);
        LimpiarCarritoCommand = new RelayCommand(LimpiarCarrito, () => !CarritoVacio);

        _ = CargarProductosAsync();
        Carrito.CollectionChanged += (_, _) => ActualizarTotales();
    }

    public async Task CargarProductosAsync()
    {
        var productos = await _productoService.ObtenerTodosAsync();
        ProductosFiltrados.Clear();
        foreach (var p in productos) ProductosFiltrados.Add(p);
    }

    private async Task BuscarProductosAsync()
    {
        if (string.IsNullOrWhiteSpace(Busqueda))
        {
            await CargarProductosAsync();
            return;
        }

        // Buscar por código exacto primero (lector de barras)
        var porCodigo = await _productoService.BuscarPorCodigoAsync(Busqueda);
        if (porCodigo != null)
        {
            AgregarProducto(porCodigo);
            Busqueda = string.Empty;
            return;
        }

        var resultados = await _productoService.BuscarAsync(Busqueda);
        ProductosFiltrados.Clear();
        foreach (var p in resultados) ProductosFiltrados.Add(p);
    }

    public void AgregarProducto(Producto? producto)
    {
        if (producto == null) return;
        if (producto.Stock <= 0)
        {
            MessageBox.Show($"'{producto.Nombre}' no tiene stock disponible.",
                "Sin stock", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var existente = Carrito.FirstOrDefault(i => i.Producto.Id == producto.Id);
        if (existente != null)
        {
            if (existente.Cantidad >= producto.Stock)
            {
                MessageBox.Show($"Stock máximo disponible: {producto.Stock}",
                    "Stock insuficiente", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            existente.Cantidad++;
        }
        else
        {
            Carrito.Add(new CarritoItem { Producto = producto });
        }
        ActualizarTotales();
    }

    private void QuitarDelCarrito(CarritoItem? item)
    {
        if (item == null) return;
        Carrito.Remove(item);
        ActualizarTotales();
    }

    private void ActualizarTotales()
    {
        OnPropertyChanged(nameof(Subtotal));
        OnPropertyChanged(nameof(Impuesto));
        OnPropertyChanged(nameof(Total));
        OnPropertyChanged(nameof(Cambio));
        OnPropertyChanged(nameof(PuedeCobrar));
        OnPropertyChanged(nameof(CarritoVacio));
    }

    private async Task CobrarAsync()
    {
        if (!PuedeCobrar) return;

        var detalles = Carrito.Select(i => new DetalleVenta
        {
            ProductoId = i.Producto.Id,
            Producto = i.Producto,
            PrecioUnitario = i.PrecioUnitario,
            Cantidad = i.Cantidad,
            Descuento = i.Descuento
        }).ToList();

        IsLoading = true;
        try
        {
            UltimaVenta = await _ventaService.ProcesarVentaAsync(detalles, MetodoPago, Pagado);
            var venta = UltimaVenta;

            LimpiarCarrito();
            await CargarProductosAsync();

            // Generar PDF siempre
            var pdfPath = _printService.GenerarPdfTicket(venta);

            // Preguntar si imprimir
            var resultado = MessageBox.Show(
                "Venta procesada correctamente.\n" +
                "Ticket: " + venta.NumeroTicket + "\n" +
                "Total: " + venta.Total.ToString("C2") + "\n" +
                "Cambio: " + venta.Cambio.ToString("C2") + "\n\n" +
                "PDF guardado en Documentos/POSApp/Tickets\n\n" +
                "¿Desea imprimir el ticket?",
                "Venta Completada",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (resultado == MessageBoxResult.Yes)
                _printService.ImprimirTicket(venta);

            StatusMessage = "✅ Ticket " + venta.NumeroTicket + " — PDF en Documentos/POSApp/Tickets";
        }
        catch (Exception ex)
        {
            MessageBox.Show("Error al procesar la venta: " + ex.Message,
                "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally { IsLoading = false; }
    }

    private void LimpiarCarrito()
    {
        Carrito.Clear();
        Pagado = 0;
        OnPropertyChanged(nameof(PagadoTexto));
        MetodoPago = MetodoPago.Efectivo;
        ActualizarTotales();
    }
}

// Generic RelayCommand<T>
public class RelayCommand<T> : System.Windows.Input.ICommand
{
    private readonly Action<T?> _execute;
    private readonly Func<T?, bool>? _canExecute;

    public RelayCommand(Action<T?> execute, Func<T?, bool>? canExecute = null)
    {
        _execute = execute;
        _canExecute = canExecute;
    }

    public event EventHandler? CanExecuteChanged
    {
        add => System.Windows.Input.CommandManager.RequerySuggested += value;
        remove => System.Windows.Input.CommandManager.RequerySuggested -= value;
    }

    public bool CanExecute(object? parameter) => _canExecute?.Invoke((T?)parameter) ?? true;
    public void Execute(object? parameter) => _execute((T?)parameter);
}
