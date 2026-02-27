using System.IO;
using System.Text.Json;

namespace POSApp.Models;

public class ConfigNegocio
{
    public string Nombre      { get; set; } = "Mi Negocio";
    public string Telefono    { get; set; } = "";
    public string Direccion   { get; set; } = "";
    public string Email       { get; set; } = "";
    public string Rfc         { get; set; } = "";
    public string PiePagina   { get; set; } = "¡Gracias por su compra!";
    public string? LogoPath   { get; set; }

    private static string FilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "POSApp", "negocio.json");

    public static ConfigNegocio Cargar()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var json = File.ReadAllText(FilePath);
                return JsonSerializer.Deserialize<ConfigNegocio>(json) ?? new ConfigNegocio();
            }
        }
        catch { }
        return new ConfigNegocio();
    }

    public void Guardar()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this,
                new JsonSerializerOptions { WriteIndented = true }));
        }
        catch { }
    }
}
