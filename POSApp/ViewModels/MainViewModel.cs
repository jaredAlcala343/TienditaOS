using POSApp.Helpers;
using POSApp.Services;

namespace POSApp.ViewModels;

public class MainViewModel : BaseViewModel
{
    public VentaViewModel         VentaVM      { get; }
    public InventarioViewModel    InventarioVM { get; }
    public ReportesViewModel      ReportesVM   { get; }
    public ConfigNegocioViewModel ConfigVM     { get; }

    private int _tabSeleccionado;
    public int TabSeleccionado { get => _tabSeleccionado; set => SetProperty(ref _tabSeleccionado, value); }

    public string FechaHora => DateTime.Now.ToString("dddd, dd MMMM yyyy  HH:mm");

    public RelayCommand IrAVentasCommand { get; }

    public MainViewModel(ProductoService productoService, VentaService ventaService,
                         ReporteService reporteService, PrintService printService,
                         ExcelImportService excelService)
    {
        VentaVM      = new VentaViewModel(productoService, ventaService, printService);
        InventarioVM = new InventarioViewModel(productoService, excelService);
        ReportesVM   = new ReportesViewModel(reporteService, ventaService, printService);
        ConfigVM     = new ConfigNegocioViewModel();

        IrAVentasCommand = new RelayCommand(() => TabSeleccionado = 0);

        var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        timer.Tick += (_, _) => OnPropertyChanged(nameof(FechaHora));
        timer.Start();
    }
}
