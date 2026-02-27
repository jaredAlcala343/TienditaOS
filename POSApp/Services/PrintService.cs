using System.Drawing;
using System.Drawing.Printing;
using System.IO;
using System.Windows;
using POSApp.Models;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

using GDIFont          = System.Drawing.Font;
using GDIFontStyle     = System.Drawing.FontStyle;
using GDIBrushes       = System.Drawing.Brushes;
using GDIPens          = System.Drawing.Pens;
using GDIStringFormat  = System.Drawing.StringFormat;
using GDIStringAlignment = System.Drawing.StringAlignment;
using GDIRectangleF    = System.Drawing.RectangleF;
using QPPageSizes      = QuestPDF.Helpers.PageSizes;

namespace POSApp.Services;

public class PrintService
{
    static PrintService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    // ── Datos del negocio (se leen siempre frescos de disco) ──────────────────
    private static ConfigNegocio Config => ConfigNegocio.Cargar();

    // ─────────────────────────────────────────────
    //  TICKET DE VENTA — PrintDialog WPF (GDI)
    // ─────────────────────────────────────────────
    public void ImprimirTicket(Venta venta)
    {
        var cfg = Config;
        var pd  = new PrintDocument();
        pd.DefaultPageSettings.PaperSize = new PaperSize("Ticket", 300, 900);
        pd.PrintPage += (s, e) => DibujarTicket(e, venta, cfg);

        var dlg = new System.Windows.Controls.PrintDialog();
        if (dlg.ShowDialog() == true)
        {
            pd.PrinterSettings.PrinterName = dlg.PrintQueue?.FullName ?? pd.PrinterSettings.PrinterName;
            pd.Print();
        }
    }

    private static void DibujarTicket(PrintPageEventArgs e, Venta venta, ConfigNegocio cfg)
    {
        var g = e.Graphics!;
        float y = 10, x = 10, w = 270f;
        var fBig  = new GDIFont("Courier New", 12, GDIFontStyle.Bold);
        var fMed  = new GDIFont("Courier New", 9,  GDIFontStyle.Bold);
        var fSm   = new GDIFont("Courier New", 8);
        var fTiny = new GDIFont("Courier New", 7);

        void Line(string txt, GDIFont f, GDIStringAlignment align = GDIStringAlignment.Near)
        {
            var sf = new GDIStringFormat { Alignment = align };
            g.DrawString(txt, f, GDIBrushes.Black, new GDIRectangleF(x, y, w, 20), sf);
            y += f.Height + 2;
        }
        void Sep() { g.DrawLine(GDIPens.Black, x, y, x + w, y); y += 4; }

        // Logo (solo impresoras que soportan imágenes)
        if (!string.IsNullOrEmpty(cfg.LogoPath) && File.Exists(cfg.LogoPath))
        {
            try
            {
                using var logo = System.Drawing.Image.FromFile(cfg.LogoPath);
                float lw = 120, lh = logo.Height * (120f / logo.Width);
                g.DrawImage(logo, x + (w - lw) / 2, y, lw, lh);
                y += lh + 4;
            }
            catch { }
        }

        Line(cfg.Nombre, fBig, GDIStringAlignment.Center);
        if (!string.IsNullOrEmpty(cfg.Telefono))  Line(cfg.Telefono, fSm, GDIStringAlignment.Center);
        if (!string.IsNullOrEmpty(cfg.Direccion)) Line(cfg.Direccion, fTiny, GDIStringAlignment.Center);
        if (!string.IsNullOrEmpty(cfg.Rfc))       Line($"RFC: {cfg.Rfc}", fTiny, GDIStringAlignment.Center);
        Line("─────────────────────────", fTiny, GDIStringAlignment.Center);
        Line($"Ticket: {venta.NumeroTicket}", fMed);
        Line($"Fecha:  {venta.Fecha:dd/MM/yyyy HH:mm}", fSm);
        Line($"Cajero: {venta.Cajero}", fSm);
        Sep();
        Line($"{"Producto",-18}{"Cant",4}{"Total",8}", fSm);
        Sep();
        foreach (var d in venta.Detalles)
        {
            var n = d.NombreProducto.Length > 18 ? d.NombreProducto[..18] : d.NombreProducto.PadRight(18);
            Line($"{n}{d.Cantidad,4}{d.PrecioUnitario * d.Cantidad,8:C2}", fTiny);
        }
        Sep();
        Line($"{"Subtotal:",-18}{venta.Subtotal,12:C2}", fSm);
        Line($"{"IVA (16%):",-18}{venta.Impuesto,12:C2}", fSm);
        Line($"{"TOTAL:",-18}{venta.Total,12:C2}", fBig);
        Line($"{"Pagado:",-18}{venta.Pagado,12:C2}", fSm);
        Line($"{"Cambio:",-18}{venta.Cambio,12:C2}", fSm);
        Sep();
        Line($"Pago: {venta.MetodoPago}", fSm);
        Sep();
        Line(string.IsNullOrEmpty(cfg.PiePagina) ? "¡Gracias por su compra!" : cfg.PiePagina, fSm, GDIStringAlignment.Center);

        e.HasMorePages = false;
    }

    // ─────────────────────────────────────────────
    //  PDF TICKET (QuestPDF)
    // ─────────────────────────────────────────────
    public string GenerarPdfTicket(Venta venta)
    {
        var cfg = Config;
        var dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "POSApp", "Tickets");
        Directory.CreateDirectory(dir);
        var filePath = Path.Combine(dir, $"Ticket_{venta.NumeroTicket}.pdf");

        Document.Create(c => c.Page(page =>
        {
            page.Size(QPPageSizes.A6);
            page.Margin(1, Unit.Centimetre);
            page.DefaultTextStyle(t => t.FontFamily("Courier New").FontSize(9));

            page.Content().Column(col =>
            {
                // Logo
                if (!string.IsNullOrEmpty(cfg.LogoPath) && File.Exists(cfg.LogoPath))
                {
                    try { col.Item().AlignCenter().Height(60).Image(cfg.LogoPath); }
                    catch { }
                }

                col.Item().AlignCenter().Text(cfg.Nombre).Bold().FontSize(14);
                if (!string.IsNullOrEmpty(cfg.Telefono))  col.Item().AlignCenter().Text(cfg.Telefono).FontSize(8);
                if (!string.IsNullOrEmpty(cfg.Direccion)) col.Item().AlignCenter().Text(cfg.Direccion).FontSize(8);
                if (!string.IsNullOrEmpty(cfg.Rfc))       col.Item().AlignCenter().Text($"RFC: {cfg.Rfc}").FontSize(8);
                col.Item().AlignCenter().Text("━━━━━━━━━━━━━━━━━━━━━").FontSize(8);

                col.Item().Text($"Ticket: {venta.NumeroTicket}");
                col.Item().Text($"Fecha:  {venta.Fecha:dd/MM/yyyy HH:mm}");
                col.Item().Text($"Cajero: {venta.Cajero}");
                col.Item().Text("━━━━━━━━━━━━━━━━━━━━━━━━━").FontSize(8);

                col.Item().Table(t =>
                {
                    t.ColumnsDefinition(cd => { cd.RelativeColumn(5); cd.RelativeColumn(1); cd.RelativeColumn(2); cd.RelativeColumn(2); });
                    t.Header(h => { h.Cell().Text("Producto").Bold(); h.Cell().AlignCenter().Text("Cant").Bold(); h.Cell().AlignRight().Text("Precio").Bold(); h.Cell().AlignRight().Text("Total").Bold(); });
                    foreach (var d in venta.Detalles)
                    {
                        t.Cell().Text(d.NombreProducto);
                        t.Cell().AlignCenter().Text(d.Cantidad.ToString());
                        t.Cell().AlignRight().Text(d.PrecioUnitario.ToString("C2"));
                        t.Cell().AlignRight().Text((d.PrecioUnitario * d.Cantidad).ToString("C2"));
                    }
                });

                col.Item().Text("━━━━━━━━━━━━━━━━━━━━━━━━━").FontSize(8);
                col.Item().Row(r => { r.RelativeItem().Text("Subtotal:"); r.ConstantItem(80).AlignRight().Text(venta.Subtotal.ToString("C2")); });
                col.Item().Row(r => { r.RelativeItem().Text("IVA (16%):"); r.ConstantItem(80).AlignRight().Text(venta.Impuesto.ToString("C2")); });
                col.Item().Row(r => { r.RelativeItem().Text("TOTAL:").Bold().FontSize(12); r.ConstantItem(80).AlignRight().Text(venta.Total.ToString("C2")).Bold().FontSize(12); });
                col.Item().Row(r => { r.RelativeItem().Text("Pagado:"); r.ConstantItem(80).AlignRight().Text(venta.Pagado.ToString("C2")); });
                col.Item().Row(r => { r.RelativeItem().Text("Cambio:"); r.ConstantItem(80).AlignRight().Text(venta.Cambio.ToString("C2")); });
                col.Item().Text("━━━━━━━━━━━━━━━━━━━━━━━━━").FontSize(8);
                col.Item().Text($"Método de pago: {venta.MetodoPago}");
                col.Item().AlignCenter().Text(string.IsNullOrEmpty(cfg.PiePagina) ? "¡Gracias por su compra!" : cfg.PiePagina).Italic();
            });
        })).GeneratePdf(filePath);

        return filePath;
    }

    // ─────────────────────────────────────────────
    //  PDF REPORTE (QuestPDF)
    // ─────────────────────────────────────────────
    public string GenerarPdfReporte(ResumenReporte resumen, DateTime inicio, DateTime fin)
    {
        var cfg = Config;
        var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "POSApp", "Reportes");
        Directory.CreateDirectory(dir);
        var filePath = Path.Combine(dir, $"Reporte_{inicio:yyyyMMdd}_{fin:yyyyMMdd}.pdf");

        Document.Create(c => c.Page(page =>
        {
            page.Size(QPPageSizes.A4);
            page.Margin(2, Unit.Centimetre);
            page.DefaultTextStyle(t => t.FontFamily("Arial").FontSize(10));

            page.Header().Column(col =>
            {
                col.Item().Row(r =>
                {
                    // Logo en header si existe
                    if (!string.IsNullOrEmpty(cfg.LogoPath) && File.Exists(cfg.LogoPath))
                    {
                        try { r.ConstantItem(80).Height(40).Image(cfg.LogoPath); r.ConstantItem(12); }
                        catch { }
                    }
                    var info = r.RelativeItem();
                    info.Column(ic =>
                    {
                        ic.Item().Text(cfg.Nombre).Bold().FontSize(18);
                        if (!string.IsNullOrEmpty(cfg.Telefono))  ic.Item().Text(cfg.Telefono).FontSize(9).FontColor("#555555");
                        if (!string.IsNullOrEmpty(cfg.Direccion)) ic.Item().Text(cfg.Direccion).FontSize(9).FontColor("#555555");
                        if (!string.IsNullOrEmpty(cfg.Rfc))       ic.Item().Text($"RFC: {cfg.Rfc}").FontSize(9).FontColor("#555555");
                    });
                    r.ConstantItem(120).AlignRight().Text(DateTime.Now.ToString("dd/MM/yyyy HH:mm")).FontSize(9);
                });
                col.Item().Text($"Reporte: {inicio:dd/MM/yyyy} — {fin:dd/MM/yyyy}").FontSize(12).FontColor("#555555");
                col.Item().LineHorizontal(1).LineColor("#AAAAAA");
                col.Item().Height(8);
            });

            page.Content().Column(col =>
            {
                col.Item().Text("Resumen General").Bold().FontSize(13);
                col.Item().Height(4);
                col.Item().Row(r =>
                {
                    KpiBox(r.RelativeItem(), "Total Ventas",   resumen.TotalVentas.ToString("C2"),     "#27AE60");
                    r.ConstantItem(10);
                    KpiBox(r.RelativeItem(), "N° Ventas",      resumen.NumeroVentas.ToString(),         "#0F3460");
                    r.ConstantItem(10);
                    KpiBox(r.RelativeItem(), "Ticket Promedio", resumen.TicketPromedio.ToString("C2"),  "#E94560");
                });
                col.Item().Height(16);

                if (resumen.VentasPorMetodo.Any())
                {
                    col.Item().Text("Por Método de Pago").Bold().FontSize(11);
                    col.Item().Height(4);
                    col.Item().Table(t =>
                    {
                        t.ColumnsDefinition(cd => { cd.RelativeColumn(3); cd.RelativeColumn(1); cd.RelativeColumn(2); });
                        t.Header(h => { TH(h.Cell(), "Método"); TH(h.Cell(), "Ventas"); TH(h.Cell(), "Total"); });
                        foreach (var m in resumen.VentasPorMetodo)
                        {
                            t.Cell().Padding(4).Text(m.Metodo);
                            t.Cell().Padding(4).AlignCenter().Text(m.Cantidad.ToString());
                            t.Cell().Padding(4).AlignRight().Text(m.Total.ToString("C2"));
                        }
                    });
                    col.Item().Height(12);
                }

                if (resumen.ProductosTop.Any())
                {
                    col.Item().Text("Top Productos").Bold().FontSize(11);
                    col.Item().Height(4);
                    col.Item().Table(t =>
                    {
                        t.ColumnsDefinition(cd => { cd.RelativeColumn(5); cd.RelativeColumn(2); cd.RelativeColumn(2); });
                        t.Header(h => { TH(h.Cell(), "Producto"); TH(h.Cell(), "Unidades"); TH(h.Cell(), "Total"); });
                        foreach (var p in resumen.ProductosTop)
                        {
                            t.Cell().Padding(4).Text(p.Nombre);
                            t.Cell().Padding(4).AlignCenter().Text(p.CantidadVendida.ToString());
                            t.Cell().Padding(4).AlignRight().Text(p.TotalGenerado.ToString("C2"));
                        }
                    });
                    col.Item().Height(12);
                }

                if (resumen.VentasPorDia.Any())
                {
                    col.Item().Text("Detalle por Día").Bold().FontSize(11);
                    col.Item().Height(4);
                    col.Item().Table(t =>
                    {
                        t.ColumnsDefinition(cd => { cd.RelativeColumn(3); cd.RelativeColumn(1); cd.RelativeColumn(2); });
                        t.Header(h => { TH(h.Cell(), "Fecha"); TH(h.Cell(), "Ventas"); TH(h.Cell(), "Total"); });
                        foreach (var d in resumen.VentasPorDia)
                        {
                            t.Cell().Padding(4).Text(d.Fecha.ToString("dd/MM/yyyy"));
                            t.Cell().Padding(4).AlignCenter().Text(d.Cantidad.ToString());
                            t.Cell().Padding(4).AlignRight().Text(d.Total.ToString("C2"));
                        }
                    });
                }
            });

            page.Footer().AlignCenter().Text(t =>
            {
                t.Span("POS System — Página "); t.CurrentPageNumber(); t.Span(" de "); t.TotalPages();
            });
        })).GeneratePdf(filePath);

        return filePath;
    }

    // ─────────────────────────────────────────────
    //  IMPRIMIR REPORTE (GDI)
    // ─────────────────────────────────────────────
    public void ImprimirReporte(ResumenReporte resumen, DateTime inicio, DateTime fin)
    {
        var cfg = Config;
        var pd = new PrintDocument();
        pd.PrintPage += (s, e) => DibujarReporte(e, resumen, inicio, fin, cfg);
        var dlg = new System.Windows.Controls.PrintDialog();
        if (dlg.ShowDialog() == true)
        {
            pd.PrinterSettings.PrinterName = dlg.PrintQueue?.FullName ?? pd.PrinterSettings.PrinterName;
            pd.Print();
        }
    }

    private static void DibujarReporte(PrintPageEventArgs e, ResumenReporte resumen, DateTime inicio, DateTime fin, ConfigNegocio cfg)
    {
        var g = e.Graphics!;
        float y = 20, x = 40;
        var fTitle = new GDIFont("Arial", 16, GDIFontStyle.Bold);
        var fHead  = new GDIFont("Arial", 11, GDIFontStyle.Bold);
        var fBody  = new GDIFont("Arial", 9);

        void L(string txt, GDIFont f) { g.DrawString(txt, f, GDIBrushes.Black, x, y); y += f.Height + 4; }
        void Sep() { g.DrawLine(GDIPens.Gray, x, y, 560, y); y += 6; }

        L(cfg.Nombre, fTitle);
        if (!string.IsNullOrEmpty(cfg.Telefono))  L(cfg.Telefono, fBody);
        if (!string.IsNullOrEmpty(cfg.Direccion)) L(cfg.Direccion, fBody);
        L($"Reporte: {inicio:dd/MM/yyyy} — {fin:dd/MM/yyyy}", fBody);
        Sep();
        L($"Total: {resumen.TotalVentas:C2}   Ventas: {resumen.NumeroVentas}   Promedio: {resumen.TicketPromedio:C2}", fHead);
        Sep();
        L("Top Productos:", fHead);
        foreach (var p in resumen.ProductosTop.Take(10))
            L($"  {p.Nombre,-30} {p.CantidadVendida,5} uds   {p.TotalGenerado,10:C2}", fBody);
        Sep();
        L("Por Método de Pago:", fHead);
        foreach (var m in resumen.VentasPorMetodo)
            L($"  {m.Metodo,-15} {m.Cantidad,5} ventas   {m.Total,10:C2}", fBody);

        e.HasMorePages = false;
    }

    // ─────────────────────────────────────────────
    //  PDF CORTE DE CAJA (QuestPDF)
    // ─────────────────────────────────────────────
    public string GenerarPdfCorte(CorteCaja corte)
    {
        var cfg = Config;
        var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "POSApp", "Cortes");
        Directory.CreateDirectory(dir);
        var filePath = Path.Combine(dir, $"Corte_{corte.FechaFin:yyyyMMdd_HHmmss}.pdf");

        Document.Create(c => c.Page(page =>
        {
            page.Size(QPPageSizes.A5);
            page.Margin(1, Unit.Centimetre);
            page.DefaultTextStyle(t => t.FontFamily("Arial").FontSize(10));

            page.Content().Column(col =>
            {
                // Logo
                if (!string.IsNullOrEmpty(cfg.LogoPath) && File.Exists(cfg.LogoPath))
                {
                    try { col.Item().AlignCenter().Height(60).Image(cfg.LogoPath); col.Item().Height(6); }
                    catch { }
                }

                col.Item().AlignCenter().Text(cfg.Nombre).Bold().FontSize(16);
                if (!string.IsNullOrEmpty(cfg.Telefono))  col.Item().AlignCenter().Text(cfg.Telefono).FontSize(9).FontColor("#555555");
                if (!string.IsNullOrEmpty(cfg.Direccion)) col.Item().AlignCenter().Text(cfg.Direccion).FontSize(9).FontColor("#555555");
                if (!string.IsNullOrEmpty(cfg.Rfc))       col.Item().AlignCenter().Text($"RFC: {cfg.Rfc}").FontSize(9).FontColor("#555555");
                col.Item().AlignCenter().Text("CORTE DE CAJA").Bold().FontSize(13).FontColor("#0F3460");
                col.Item().AlignCenter().Text("━━━━━━━━━━━━━━━━━━━━━━━━━").FontSize(8);
                col.Item().Height(6);

                col.Item().Row(r => { r.RelativeItem().Text("Fecha inicio:"); r.ConstantItem(130).AlignRight().Text(corte.FechaInicio.ToString("dd/MM/yyyy HH:mm")); });
                col.Item().Row(r => { r.RelativeItem().Text("Fecha cierre:"); r.ConstantItem(130).AlignRight().Text(corte.FechaFin.ToString("dd/MM/yyyy HH:mm")); });
                col.Item().Row(r => { r.RelativeItem().Text("Cajero:"); r.ConstantItem(130).AlignRight().Text(corte.Cajero ?? "Admin"); });
                col.Item().Height(6);
                col.Item().Text("━━━━━━━━━━━━━━━━━━━━━━━━━").FontSize(8);
                col.Item().Height(4);

                col.Item().Row(r => { r.RelativeItem().Text("Fondo inicial:"); r.ConstantItem(130).AlignRight().Text(corte.FondoInicial.ToString("C2")); });
                col.Item().Height(8);
                col.Item().Text("Desglose por método de pago:").Bold();
                col.Item().Height(4);
                col.Item().Row(r => { r.RelativeItem().Text("  Efectivo:");      r.ConstantItem(130).AlignRight().Text(corte.TotalEfectivo.ToString("C2")); });
                col.Item().Row(r => { r.RelativeItem().Text("  Tarjeta:");       r.ConstantItem(130).AlignRight().Text(corte.TotalTarjeta.ToString("C2")); });
                col.Item().Row(r => { r.RelativeItem().Text("  Transferencia:"); r.ConstantItem(130).AlignRight().Text(corte.TotalTransferencia.ToString("C2")); });
                col.Item().Height(6);
                col.Item().Text("━━━━━━━━━━━━━━━━━━━━━━━━━").FontSize(8);
                col.Item().Height(4);

                col.Item().Row(r => { r.RelativeItem().Text("Total ventas:").Bold(); r.ConstantItem(130).AlignRight().Text(corte.TotalVentas.ToString("C2")).Bold(); });
                col.Item().Row(r => { r.RelativeItem().Text("Número de ventas:"); r.ConstantItem(130).AlignRight().Text(corte.NumeroVentas.ToString()); });
                col.Item().Height(6);

                col.Item().Background("#27AE60").Padding(10).Row(r =>
                {
                    r.RelativeItem().Text("FONDO FINAL EN CAJA:").FontColor("#FFFFFF").Bold().FontSize(12);
                    r.ConstantItem(130).AlignRight().Text(corte.FondoFinal.ToString("C2")).FontColor("#FFFFFF").Bold().FontSize(14);
                });

                col.Item().Height(12);
                col.Item().AlignCenter().Text("Generado por POS System").FontSize(8).FontColor("#888888");
            });
        })).GeneratePdf(filePath);

        return filePath;
    }

    // ─────────────────────────────────────────────
    //  IMPRIMIR CORTE (GDI)
    // ─────────────────────────────────────────────
    public void ImprimirCorte(CorteCaja corte)
    {
        var cfg = Config;
        var pd  = new PrintDocument();
        pd.DefaultPageSettings.PaperSize = new PaperSize("Ticket", 300, 900);
        pd.PrintPage += (s, e) => DibujarCorte(e, corte, cfg);

        var dlg = new System.Windows.Controls.PrintDialog();
        if (dlg.ShowDialog() == true)
        {
            pd.PrinterSettings.PrinterName = dlg.PrintQueue?.FullName ?? pd.PrinterSettings.PrinterName;
            pd.Print();
        }
    }

    private static void DibujarCorte(PrintPageEventArgs e, CorteCaja corte, ConfigNegocio cfg)
    {
        var g = e.Graphics!;
        float y = 10, x = 10, w = 270f;
        var fBig  = new GDIFont("Courier New", 12, GDIFontStyle.Bold);
        var fMed  = new GDIFont("Courier New", 9,  GDIFontStyle.Bold);
        var fSm   = new GDIFont("Courier New", 8);
        var fTiny = new GDIFont("Courier New", 7);

        void Line(string txt, GDIFont f, GDIStringAlignment align = GDIStringAlignment.Near)
        {
            var sf = new GDIStringFormat { Alignment = align };
            g.DrawString(txt, f, GDIBrushes.Black, new GDIRectangleF(x, y, w, 20), sf);
            y += f.Height + 2;
        }
        void Sep() { g.DrawLine(GDIPens.Black, x, y, x + w, y); y += 4; }

        Line(cfg.Nombre, fBig, GDIStringAlignment.Center);
        if (!string.IsNullOrEmpty(cfg.Telefono))  Line(cfg.Telefono, fTiny, GDIStringAlignment.Center);
        if (!string.IsNullOrEmpty(cfg.Direccion)) Line(cfg.Direccion, fTiny, GDIStringAlignment.Center);
        Line("CORTE DE CAJA", fMed, GDIStringAlignment.Center);
        Line("─────────────────────────", fTiny, GDIStringAlignment.Center);
        Line($"Inicio: {corte.FechaInicio:dd/MM/yyyy HH:mm}", fSm);
        Line($"Cierre: {corte.FechaFin:dd/MM/yyyy HH:mm}", fSm);
        Line($"Cajero: {corte.Cajero ?? "Admin"}", fSm);
        Sep();
        Line($"{"Fondo inicial:",-20}{corte.FondoInicial,10:C2}", fSm);
        Sep();
        Line("Ventas por método:", fMed);
        Line($"{"  Efectivo:",-20}{corte.TotalEfectivo,10:C2}", fSm);
        Line($"{"  Tarjeta:",-20}{corte.TotalTarjeta,10:C2}", fSm);
        Line($"{"  Transferencia:",-20}{corte.TotalTransferencia,10:C2}", fSm);
        Sep();
        Line($"{"Total ventas:",-20}{corte.TotalVentas,10:C2}", fMed);
        Line($"{"Num. ventas:",-20}{corte.NumeroVentas,10}", fSm);
        Sep();
        Line($"{"FONDO FINAL:",-20}{corte.FondoFinal,10:C2}", fBig);
        Sep();
        Line("POS System", fTiny, GDIStringAlignment.Center);

        e.HasMorePages = false;
    }

    // ── Helpers QuestPDF ──────────────────────────────────────────────────────
    private static void KpiBox(IContainer container, string label, string value, string hexColor) =>
        container.Background(hexColor).Padding(12).Column(c =>
        {
            c.Item().Text(label).FontColor("#FFFFFF").FontSize(9);
            c.Item().Text(value).FontColor("#FFFFFF").Bold().FontSize(14);
        });

    private static void TH(IContainer cell, string text) =>
        cell.Background("#0F3460").Padding(6).Text(text).FontColor("#FFFFFF").Bold().FontSize(9);
}
