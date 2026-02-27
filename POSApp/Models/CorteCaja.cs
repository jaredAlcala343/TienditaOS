namespace POSApp.Models;
public class CorteCaja
{
    public int      Id                 { get; set; }
    public DateTime FechaInicio        { get; set; }
    public DateTime FechaFin           { get; set; } = DateTime.Now;
    public decimal  FondoInicial       { get; set; }
    public decimal  TotalEfectivo      { get; set; }
    public decimal  TotalTarjeta       { get; set; }
    public decimal  TotalTransferencia { get; set; }
    public decimal  TotalVentas        { get; set; }
    public int      NumeroVentas       { get; set; }
    public decimal  TotalCancelaciones { get; set; }
    public decimal  FondoFinal         => FondoInicial + TotalEfectivo;
    public string?  Cajero             { get; set; }
    public string?  Notas              { get; set; }
}
