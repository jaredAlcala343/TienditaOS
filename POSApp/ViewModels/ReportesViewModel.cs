using System.Collections.ObjectModel;
using System.Diagnostics;
using POSApp.Helpers;
using POSApp.Models;
using POSApp.Services;

namespace POSApp.ViewModels;

public class ReportesViewModel : BaseViewModel
{
    private readonly ReporteService _reporteService;
    private readonly VentaService _ventaService;
    private readonly PrintService _printService;
    private ResumenReporte? _ultimoResumen;

    private DateTime _fechaInicio = DateTime.Today;
    public DateTime FechaInicio
    {
        get => _fechaInicio;
        set => SetProperty(ref _fechaInicio, value);
    }

    private DateTime _fechaFin = DateTime.Today;
    public DateTime FechaFin
    {
        get => _fechaFin;
        set => SetProperty(ref _fechaFin, value);
    }

    private decimal _totalVentas;
    public decimal TotalVentas { get => _totalVentas; set => SetProperty(ref _totalVentas, value); }

    private int _numeroVentas;
    public int NumeroVentas { get => _numeroVentas; set => SetProperty(ref _numeroVentas, value); }

    private decimal _ticketPromedio;
    public decimal TicketPromedio { get => _ticketPromedio; set => SetProperty(ref _ticketPromedio, value); }

    public ObservableCollection<VentaPorDia> VentasPorDia { get; } = new();
    public ObservableCollection<ProductoTop> ProductosTop { get; } = new();
    public ObservableCollection<VentaPorMetodo> VentasPorMetodo { get; } = new();
    public ObservableCollection<Venta> VentasDetalle { get; } = new();
    public ObservableCollection<CorteCaja> CortesCaja { get; } = new();

    private decimal _fondoInicial = 1000m;
    public decimal FondoInicial { get => _fondoInicial; set => SetProperty(ref _fondoInicial, value); }

    // String wrapper para el TextBox — evita FormatException con campo vacío
    public string FondoInicialTexto
    {
        get => _fondoInicial == 0 ? string.Empty : _fondoInicial.ToString("F2");
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                FondoInicial = 0;
            else if (decimal.TryParse(value, System.Globalization.NumberStyles.Any,
                         System.Globalization.CultureInfo.InvariantCulture, out var r))
                FondoInicial = r;
            else if (decimal.TryParse(value, out var r2))
                FondoInicial = r2;
            OnPropertyChanged();
        }
    }

    public RelayCommand ConsultarCommand { get; }
    public RelayCommand GenerarCorteCommand { get; }
    public RelayCommand HoyCommand { get; }
    public RelayCommand SemanaCommand { get; }
    public RelayCommand MesCommand { get; }
    public RelayCommand ImprimirReporteCommand { get; }
    public RelayCommand GenerarPdfReporteCommand { get; }

    public ReportesViewModel(ReporteService reporteService, VentaService ventaService, PrintService printService)
    {
        _reporteService = reporteService;
        _ventaService = ventaService;
        _printService = printService;

        ConsultarCommand = new RelayCommand(async () => await ConsultarAsync());
        GenerarCorteCommand = new RelayCommand(async () => await GenerarCorteAsync());
        HoyCommand = new RelayCommand(() => { FechaInicio = DateTime.Today; FechaFin = DateTime.Today; _ = ConsultarAsync(); });
        SemanaCommand = new RelayCommand(() => { FechaInicio = DateTime.Today.AddDays(-7); FechaFin = DateTime.Today; _ = ConsultarAsync(); });
        MesCommand = new RelayCommand(() => { FechaInicio = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1); FechaFin = DateTime.Today; _ = ConsultarAsync(); });
        ImprimirReporteCommand = new RelayCommand(ImprimirReporte, () => _ultimoResumen != null);
        GenerarPdfReporteCommand = new RelayCommand(GenerarPdfReporte, () => _ultimoResumen != null);

        _ = ConsultarAsync();
    }

    private async Task ConsultarAsync()
    {
        IsLoading = true;
        try
        {
            var resumen = await _reporteService.ObtenerResumenAsync(FechaInicio, FechaFin);

            TotalVentas = resumen.TotalVentas;
            NumeroVentas = resumen.NumeroVentas;
            TicketPromedio = resumen.TicketPromedio;

            VentasPorDia.Clear();
            foreach (var v in resumen.VentasPorDia) VentasPorDia.Add(v);

            ProductosTop.Clear();
            foreach (var p in resumen.ProductosTop) ProductosTop.Add(p);

            VentasPorMetodo.Clear();
            foreach (var m in resumen.VentasPorMetodo) VentasPorMetodo.Add(m);

            var ventas = await _ventaService.ObtenerVentasPorRangoAsync(FechaInicio, FechaFin);
            VentasDetalle.Clear();
            foreach (var v in ventas) VentasDetalle.Add(v);

            var cortes = await _reporteService.ObtenerCortesCajaAsync(FechaInicio, FechaFin);
            CortesCaja.Clear();
            foreach (var c in cortes) CortesCaja.Add(c);

            _ultimoResumen = resumen;
            StatusMessage = $"✅ Reporte actualizado: {NumeroVentas} ventas | Total: {TotalVentas:C2}";
        }
        finally { IsLoading = false; }
    }

    private async Task GenerarCorteAsync()
    {
        IsLoading = true;
        try
        {
            var corte = await _ventaService.GenerarCorteAsync(FondoInicial);

            // Generar PDF automáticamente
            var pdfPath = _printService.GenerarPdfCorte(corte);

            // Preguntar si imprimir ticket
            var resp = System.Windows.MessageBox.Show(
                $"Corte generado correctamente.\n\n" +
                $"Ventas del día: {corte.NumeroVentas}\n" +
                $"Total ventas:   {corte.TotalVentas:C2}\n" +
                $"Efectivo:       {corte.TotalEfectivo:C2}\n" +
                $"Tarjeta:        {corte.TotalTarjeta:C2}\n" +
                $"Transferencia:  {corte.TotalTransferencia:C2}\n" +
                $"Fondo inicial:  {corte.FondoInicial:C2}\n" +
                $"─────────────────────\n" +
                $"FONDO FINAL:    {corte.FondoFinal:C2}\n\n" +
                $"PDF guardado en Documentos/POSApp/Cortes\n\n" +
                $"¿Desea imprimir el corte?",
                "Corte de Caja",
                System.Windows.MessageBoxButton.YesNo,
                System.Windows.MessageBoxImage.Information);

            if (resp == System.Windows.MessageBoxResult.Yes)
                _printService.ImprimirCorte(corte);

            // Abrir PDF automáticamente
            try
            {
                System.Diagnostics.Process.Start(
                    new System.Diagnostics.ProcessStartInfo(pdfPath) { UseShellExecute = true });
            }
            catch { /* Si no puede abrir el PDF, no es crítico */ }

            StatusMessage = $"✅ Corte: {corte.NumeroVentas} ventas | Fondo final: {corte.FondoFinal:C2} | PDF en Documentos/POSApp/Cortes";
            await ConsultarAsync();
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"Error al generar corte: {ex.Message}", "Error",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
        finally { IsLoading = false; }
    }
    private void ImprimirReporte()
    {
        if (_ultimoResumen == null) return;
        _printService.ImprimirReporte(_ultimoResumen, FechaInicio, FechaFin);
    }

    private void GenerarPdfReporte()
    {
        if (_ultimoResumen == null) return;
        try
        {
            var path = _printService.GenerarPdfReporte(_ultimoResumen, FechaInicio, FechaFin);
            StatusMessage = $"✅ PDF guardado en: {path}";
            // Abrir el PDF automáticamente
            Process.Start(new System.Diagnostics.ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"Error al generar PDF: {ex.Message}", "Error",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
    }
}
