using System.Windows;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using POSApp.Data;
using POSApp.Services;
using POSApp.ViewModels;
using POSApp.Views;

namespace POSApp;

public partial class App : Application
{
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        try
        {
            // Registrar el factory para que cada operación tenga su propio contexto limpio
            var services = new ServiceCollection();
            services.AddDbContextFactory<AppDbContext>(opts =>
            {
                var path = System.IO.Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "POSApp", "pos.db");
                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
                opts.UseSqlite($"Data Source={path}");
            });

            var provider = services.BuildServiceProvider();
            var factory  = provider.GetRequiredService<IDbContextFactory<AppDbContext>>();

            // Crear tablas (si no existen) y sembrar categorías por defecto
            await using (var db = await factory.CreateDbContextAsync())
            {
                await db.Database.EnsureCreatedAsync();
                await db.SeedAsync();
            }

            var productoService = new ProductoService(factory);
            var ventaService    = new VentaService(factory, productoService);
            var reporteService  = new ReporteService(factory);
            var printService    = new PrintService();
            var excelService    = new ExcelImportService(factory);

            var mainVm     = new MainViewModel(productoService, ventaService, reporteService, printService, excelService);
            var mainWindow = new MainWindow { DataContext = mainVm };
            mainWindow.Show();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error al iniciar:\n{ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown();
        }
    }
}
