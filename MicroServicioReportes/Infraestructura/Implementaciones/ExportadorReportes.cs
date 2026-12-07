using ClosedXML.Excel;
using MicroServicioReportes.Aplicacion.Puertos;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace MicroServicioReportes.Infraestructura.Implementaciones;

public sealed class ExportadorReportes : IExportadorReportes
{
    public byte[] Pdf(TablaReporte tabla)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        return Document.Create(documento => documento.Page(pagina =>
        {
            pagina.Size(PageSizes.A4.Landscape());
            pagina.Margin(25);
            pagina.DefaultTextStyle(t => t.FontSize(9));
            pagina.Header().Column(c =>
            {
                c.Item().Text("FERRETERÍA JOEL").Bold().FontSize(16);
                c.Item().Text(tabla.Titulo).Bold().FontSize(13);
                c.Item().Text(tabla.Criterios);
                c.Item().Text($"Generado por: {tabla.Usuario} | {tabla.Fecha:dd/MM/yyyy HH:mm} (Bolivia UTC-4)");
                c.Item().PaddingVertical(8).Text(tabla.Resumen).Bold();
            });
            pagina.Content().Table(t =>
            {
                t.ColumnsDefinition(c => { foreach (var _ in tabla.Columnas) c.RelativeColumn(); });
                t.Header(h =>
                {
                    foreach (string columna in tabla.Columnas)
                        h.Cell().Background(Colors.Grey.Lighten2).Padding(5).Text(columna).Bold();
                });
                foreach (var fila in tabla.Filas)
                    foreach (object valor in fila)
                        t.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(5)
                            .Text(valor is decimal numero ? numero.ToString("N2") : valor.ToString());
                if (tabla.Filas.Count == 0)
                    t.Cell().ColumnSpan((uint)tabla.Columnas.Length).Padding(10)
                        .Text("Sin datos para los filtros seleccionados.");
            });
            pagina.Footer().AlignRight().Text(t => { t.Span("Página "); t.CurrentPageNumber(); });
        })).GeneratePdf();
    }

    public byte[] Excel(TablaReporte tabla)
    {
        using var libro = new XLWorkbook();
        var hoja = libro.Worksheets.Add("Reporte");
        hoja.Cell(1, 1).Value = tabla.Titulo;
        hoja.Cell(2, 1).Value = tabla.Criterios;
        hoja.Cell(3, 1).Value = $"{tabla.Usuario} | {tabla.Fecha:dd/MM/yyyy HH:mm} Bolivia UTC-4";
        hoja.Cell(4, 1).Value = tabla.Resumen;
        for (int c = 0; c < tabla.Columnas.Length; c++)
            hoja.Cell(6, c + 1).Value = tabla.Columnas[c];
        for (int f = 0; f < tabla.Filas.Count; f++)
            for (int c = 0; c < tabla.Columnas.Length; c++)
            {
                var celda = hoja.Cell(f + 7, c + 1);
                switch (tabla.Filas[f][c])
                {
                    case int entero: celda.Value = entero; break;
                    case decimal numero:
                        celda.Value = (double)numero;
                        celda.Style.NumberFormat.Format = "#,##0.00";
                        break;
                    // Value escribe texto, nunca fórmulas procedentes del catálogo.
                    default: celda.Value = tabla.Filas[f][c].ToString(); break;
                }
            }
        hoja.Range(6, 1, 6, tabla.Columnas.Length).Style.Font.Bold = true;
        hoja.Range(6, 1, Math.Max(6, tabla.Filas.Count + 6), tabla.Columnas.Length).SetAutoFilter();
        hoja.SheetView.FreezeRows(6);
        hoja.Columns(1, tabla.Columnas.Length).AdjustToContents(6, Math.Max(6, tabla.Filas.Count + 6));
        foreach (var columna in hoja.Columns(1, tabla.Columnas.Length))
            columna.Width = Math.Clamp(columna.Width, 12, 45);
        using var salida = new MemoryStream();
        libro.SaveAs(salida);
        return salida.ToArray();
    }
}
