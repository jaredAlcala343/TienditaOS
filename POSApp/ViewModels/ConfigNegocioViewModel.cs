using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using POSApp.Helpers;
using POSApp.Models;

namespace POSApp.ViewModels;

public class ConfigNegocioViewModel : BaseViewModel
{
    private ConfigNegocio _config;

    // ── Campos editables ──────────────────────────────────────────────────────
    private string _nombre = "";
    public string Nombre
    {
        get => _nombre;
        set { SetProperty(ref _nombre, value); OnPropertyChanged(nameof(TicketPreview)); }
    }

    private string _telefono = "";
    public string Telefono
    {
        get => _telefono;
        set { SetProperty(ref _telefono, value); OnPropertyChanged(nameof(TicketPreview)); }
    }

    private string _direccion = "";
    public string Direccion
    {
        get => _direccion;
        set { SetProperty(ref _direccion, value); OnPropertyChanged(nameof(TicketPreview)); }
    }

    private string _email = "";
    public string Email
    {
        get => _email;
        set { SetProperty(ref _email, value); OnPropertyChanged(nameof(TicketPreview)); }
    }

    private string _rfc = "";
    public string Rfc
    {
        get => _rfc;
        set { SetProperty(ref _rfc, value); OnPropertyChanged(nameof(TicketPreview)); }
    }

    private string _piePagina = "¡Gracias por su compra!";
    public string PiePagina
    {
        get => _piePagina;
        set { SetProperty(ref _piePagina, value); OnPropertyChanged(nameof(TicketPreview)); }
    }

    private string? _logoPath;
    public string? LogoPath
    {
        get => _logoPath;
        set
        {
            SetProperty(ref _logoPath, value);
            OnPropertyChanged(nameof(TieneLogoPath));
            OnPropertyChanged(nameof(LogoNombre));
            OnPropertyChanged(nameof(LogoImagen));
            OnPropertyChanged(nameof(TicketPreview));
        }
    }

    public bool TieneLogoPath => !string.IsNullOrEmpty(LogoPath) && System.IO.File.Exists(LogoPath ?? "");
    public string LogoNombre  => TieneLogoPath ? System.IO.Path.GetFileName(LogoPath!) : "Sin logo";

    public ImageSource? LogoImagen
    {
        get
        {
            if (!TieneLogoPath) return null;
            try
            {
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.UriSource = new Uri(LogoPath!, UriKind.Absolute);
                bmp.EndInit();
                return bmp;
            }
            catch { return null; }
        }
    }

    // ── Vista previa del ticket (texto simulado) ──────────────────────────────
    public string TicketPreview
    {
        get
        {
            var sep  = "─────────────────────────";
            var sep2 = "═════════════════════════";
            var lines = new System.Text.StringBuilder();

            void C(string t) => lines.AppendLine(t.PadLeft((25 + t.Length) / 2).PadRight(25));
            void L(string t) => lines.AppendLine(t);
            void S()         => lines.AppendLine(sep);

            C(string.IsNullOrWhiteSpace(Nombre) ? "MI NEGOCIO" : Nombre.ToUpper());
            if (!string.IsNullOrWhiteSpace(Telefono))  C(Telefono);
            if (!string.IsNullOrWhiteSpace(Direccion)) C(Direccion);
            if (!string.IsNullOrWhiteSpace(Rfc))       C($"RFC: {Rfc}");
            S();
            L($"Ticket:  TKT-{DateTime.Today:yyyyMMdd}-1234");
            L($"Fecha:   {DateTime.Now:dd/MM/yyyy HH:mm}");
            L($"Cajero:  Admin");
            S();
            L($"{"Producto",-15}{"Cant",4}{"Total",6}");
            S();
            L($"{"Café Americano",-15}{1,4}{"$45.00",6}");
            L($"{"Croissant",-15}{2,4}{"$60.00",6}");
            L($"{"Jugo Naranja",-15}{1,4}{"$35.00",6}");
            S();
            L($"{"Subtotal:",-18}{"$120.69",7}");
            L($"{"IVA (16%):",-18}{"$19.31",7}");
            lines.AppendLine(sep2);
            L($"{"TOTAL:",-18}{"$140.00",7}");
            lines.AppendLine(sep2);
            L($"{"Pagado:",-18}{"$200.00",7}");
            L($"{"Cambio:",-18}{"$60.00",7}");
            S();
            L($"Pago: Efectivo");
            S();
            C(string.IsNullOrWhiteSpace(PiePagina) ? "¡Gracias por su compra!" : PiePagina);
            if (!string.IsNullOrWhiteSpace(Email)) C(Email);

            return lines.ToString();
        }
    }

    // ── Comandos ──────────────────────────────────────────────────────────────
    public RelayCommand GuardarCommand         { get; }
    public RelayCommand SeleccionarLogoCommand { get; }
    public RelayCommand QuitarLogoCommand      { get; }

    public ConfigNegocioViewModel()
    {
        _config = ConfigNegocio.Cargar();
        CargarDesdeConfig();

        GuardarCommand         = new RelayCommand(Guardar);
        SeleccionarLogoCommand = new RelayCommand(SeleccionarLogo);
        QuitarLogoCommand      = new RelayCommand(() =>
        {
            LogoPath = null;
            StatusMessage = "Logo eliminado. Pulsa Guardar para confirmar.";
        });
    }

    private void CargarDesdeConfig()
    {
        Nombre    = _config.Nombre;
        Telefono  = _config.Telefono;
        Direccion = _config.Direccion;
        Email     = _config.Email;
        Rfc       = _config.Rfc;
        PiePagina = _config.PiePagina;
        LogoPath  = _config.LogoPath;
    }

    private void Guardar()
    {
        if (string.IsNullOrWhiteSpace(Nombre))
        {
            MessageBox.Show("El nombre del negocio es obligatorio.", "Validación",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        _config.Nombre    = Nombre.Trim();
        _config.Telefono  = Telefono.Trim();
        _config.Direccion = Direccion.Trim();
        _config.Email     = Email.Trim();
        _config.Rfc       = Rfc.Trim();
        _config.PiePagina = PiePagina.Trim();
        _config.LogoPath  = LogoPath;

        _config.Guardar();
        StatusMessage = "✅ Configuración guardada. Los próximos tickets usarán estos datos.";
    }

    private void SeleccionarLogo()
    {
        var dlg = new OpenFileDialog
        {
            Title  = "Seleccionar logo del negocio",
            Filter = "Imágenes (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp"
        };
        if (dlg.ShowDialog() != true) return;
        try
        {
            var destDir  = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "POSApp", "Logo");
            System.IO.Directory.CreateDirectory(destDir);
            var ext      = System.IO.Path.GetExtension(dlg.FileName);
            var destFile = System.IO.Path.Combine(destDir, $"logo{ext}");
            System.IO.File.Copy(dlg.FileName, destFile, overwrite: true);
            LogoPath = destFile;
            StatusMessage = $"Logo seleccionado: {LogoNombre}. Pulsa Guardar para confirmar.";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error al copiar el logo:\n{ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    public ConfigNegocio ObtenerConfig() => ConfigNegocio.Cargar();
}
