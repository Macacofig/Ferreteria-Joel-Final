using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using MicroServicioReportes.Aplicacion.Puertos;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace MicroServicioReportes.Infraestructura.Implementaciones;

public sealed class ExportadorReportes : IExportadorReportes
{
    private const string Empresa = "FERRETERÍA JOEL";
    private const string Sistema = "SISTEMA DE GESTIÓN";
    private const string Moneda = "Bs";
    private const string ZonaHorariaTexto = "Bolivia, America/La_Paz (UTC-4)";

    // Paleta corporativa (sitio web): 65% blanco, 20% dorado, 10% negro, 5% gris
    private static readonly string AmarilloDorado = "#EFCA50";   // encabezados / acento principal
    private static readonly string DoradoOscuro = "#92702F";     // detalles de marca / acentos
    private static readonly string NegroCarbon = "#242424";      // títulos, importes y textos principales
    private static readonly string GrisMedio = "#858585";        // subtítulos, metadatos y textos secundarios
    private static readonly string GrisClaro = "#D1D1D1";        // bordes y separadores
    private static readonly string BlancoHumo = "#F5F5F5";       // fondos secundarios y filas alternadas
    private static readonly string BlancoPuro = "#FFFFFF";       // fondo principal

    private static readonly string AzulPrincipal = AmarilloDorado;
    private static readonly string AzulSecundario = DoradoOscuro;
    private static readonly string AzulComplementario = DoradoOscuro;
    private static readonly string FondoIndicadores = BlancoHumo;
    private static readonly string FilaAlternadaColor = BlancoHumo;
    private static readonly string TextoPrincipal = NegroCarbon;
    private static readonly string TextoSecundario = GrisMedio;
    private static readonly string BordeSuave = GrisClaro;
    private static readonly string VerdeMonetario = NegroCarbon;
    private static readonly string[] PaletaGrafico = ["#EFCA50", "#92702F", "#242424", "#858585", "#C7A43B", "#A67F35", "#6E6E6E", "#D1D1D1"];

    private static readonly CultureInfo CulturaBolivia = CrearCulturaBolivia();

    public byte[] Pdf(TablaReporte tabla)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        var ctx = ConstruirContexto(tabla);

        return Document.Create(documento =>
        {
            documento.Page(pagina =>
            {
                pagina.Size(PageSizes.A4.Landscape());
                pagina.Margin(24);
                pagina.DefaultTextStyle(t => t.FontSize(9).FontFamily("Arial").FontColor(TextoPrincipal));
                pagina.Header().Element(c => EncabezadoPdf(c, ctx));
                pagina.Content().Element(c => ContenidoPdf(c, ctx));
                pagina.Footer().Element(c => PiePdf(c, ctx));
            });
        }).GeneratePdf();
    }

    public byte[] Excel(TablaReporte tabla)
    {
        var ctx = ConstruirContexto(tabla);
        using var libro = new XLWorkbook();
        var hoja = libro.Worksheets.Add("Reporte");

        int colInicio = 2; // B
        int colFinDatos = colInicio + Math.Max(1, tabla.Columnas.Length) - 1;
        int colFin = colFinDatos; // ancho visual común = ancho real de la tabla
        int fila = 3; // B3 inicio

        // Fondo exterior (margen visual)
        hoja.Style.Fill.BackgroundColor = XLColor.FromHtml(BlancoPuro);
        hoja.Column(1).Width = 2.5;
        hoja.Row(1).Height = 10;
        hoja.Row(2).Height = 10;

        // Anchos desde el inicio para que KPIs y bloques usen medidas reales
        AplicarAnchos(hoja, tabla, colInicio, colFin);

        // 1) Encabezado corporativo
        hoja.Cell(fila, colInicio).Value = $"{Empresa} | {Sistema}";
        var r1 = hoja.Range(fila, colInicio, fila, colFin);
        r1.Merge();
        EstiloBloque(r1, AzulPrincipal, NegroCarbon, 13, true, XLAlignmentHorizontalValues.Left);
        r1.Style.Alignment.Indent = 1;
        hoja.Row(fila).Height = 28;
        fila++;

        hoja.Cell(fila, colInicio).Value = ctx.Titulo;
        var r2 = hoja.Range(fila, colInicio, fila, colFin);
        r2.Merge();
        EstiloBloque(r2, AzulPrincipal, NegroCarbon, 20, true, XLAlignmentHorizontalValues.Left);
        r2.Style.Alignment.Indent = 1;
        hoja.Row(fila).Height = 34;
        fila++;

        hoja.Cell(fila, colInicio).Value = ctx.Subtitulo;
        var r3 = hoja.Range(fila, colInicio, fila, colFin);
        r3.Merge();
        EstiloBloque(r3, AzulSecundario, BlancoPuro, 11, false, XLAlignmentHorizontalValues.Left);
        r3.Style.Alignment.Indent = 1;
        hoja.Row(fila).Height = 20;
        fila++;

        fila++; // separación
        hoja.Row(fila - 1).Height = 10;

        // 2) Metadatos y filtros (bloques independientes)
        fila = EscribirMetadatosExcel(hoja, ctx, fila, colInicio, colFin);
        fila++; // separación
        hoja.Row(fila - 1).Height = 10;

        // 3) KPI cards reales
        fila = EscribirKpisExcelTarjetas(hoja, ctx, fila, colInicio, colFin);
        fila++; // separación
        hoja.Row(fila - 1).Height = 10;

        // 4) Tabla
        hoja.Cell(fila, colInicio).Value = "Detalle de resultados";
        var rt = hoja.Range(fila, colInicio, fila, colFin);
        rt.Merge();
        EstiloBloque(rt, BlancoPuro, DoradoOscuro, 12, true, XLAlignmentHorizontalValues.Left);
        rt.Style.Alignment.Indent = 1;
        hoja.Row(fila).Height = 20;
        fila++;

        int filaEncabezado = fila;
        for (int c = 0; c < tabla.Columnas.Length; c++)
            hoja.Cell(filaEncabezado, colInicio + c).Value = tabla.Columnas[c];

        for (int f = 0; f < tabla.Filas.Count; f++)
        {
            for (int c = 0; c < tabla.Columnas.Length; c++)
            {
                var celda = hoja.Cell(filaEncabezado + 1 + f, colInicio + c);
                object valor = c < tabla.Filas[f].Length ? tabla.Filas[f][c] : "";
                EscribirCelda(celda, valor, tabla.Columnas[c]);
            }
        }

        int ultimaFilaDatos = tabla.Filas.Count == 0 ? filaEncabezado : filaEncabezado + tabla.Filas.Count;
        bool tieneTotal = tabla.Filas.Count > 0 && ctx.Totales.Count > 0;
        int filaTotal = ultimaFilaDatos + 1;

        if (tieneTotal)
        {
            for (int c = 0; c < tabla.Columnas.Length; c++)
            {
                var celda = hoja.Cell(filaTotal, colInicio + c);
                if (ctx.Totales.TryGetValue(c, out var total))
                {
                    if (total.EsTexto)
                        celda.Value = total.Texto ?? "";
                    else
                    {
                        celda.Value = (double)total.Numero;
                        celda.Style.NumberFormat.Format = total.FormatoExcel;
                    }
                    celda.Style.Font.Bold = true;
                }
                else if (c == 0)
                {
                    celda.Value = "TOTAL GENERAL";
                    celda.Style.Font.Bold = true;
                }
            }

            // Mantener "TOTAL GENERAL" en una sola línea.
            var celdaEtiquetaTotal = hoja.Cell(filaTotal, colInicio);
            celdaEtiquetaTotal.Style.Alignment.WrapText = false;
            if (!ctx.Totales.ContainsKey(0) && tabla.Columnas.Length > 1 && !ctx.Totales.ContainsKey(1))
            {
                var rangoEtiqueta = hoja.Range(filaTotal, colInicio, filaTotal, colInicio + 1);
                rangoEtiqueta.Merge();
                rangoEtiqueta.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
                rangoEtiqueta.Style.Alignment.Indent = 1;
                rangoEtiqueta.Style.Alignment.WrapText = false;
                rangoEtiqueta.Style.Font.Bold = true;
            }

            var rangoTotal = hoja.Range(filaTotal, colInicio, filaTotal, colFinDatos);
            rangoTotal.Style.Fill.BackgroundColor = XLColor.FromHtml(BlancoHumo);
            rangoTotal.Style.Font.FontColor = XLColor.FromHtml(NegroCarbon);
            rangoTotal.Style.Border.TopBorder = XLBorderStyleValues.Medium;
            rangoTotal.Style.Border.TopBorderColor = XLColor.FromHtml(DoradoOscuro);
            rangoTotal.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
            rangoTotal.Style.Border.BottomBorderColor = XLColor.FromHtml(BordeSuave);
            rangoTotal.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            hoja.Row(filaTotal).Height = 20;
        }

        int ultimaFilaTabla = tieneTotal ? filaTotal : Math.Max(filaEncabezado, ultimaFilaDatos);

        // Estilo encabezado tabla
        var encabezado = hoja.Range(filaEncabezado, colInicio, filaEncabezado, colFinDatos);
        encabezado.Style.Font.Bold = true;
        encabezado.Style.Font.FontSize = 11;
        encabezado.Style.Font.FontColor = XLColor.FromHtml(NegroCarbon);
        encabezado.Style.Fill.BackgroundColor = XLColor.FromHtml(AzulPrincipal);
        encabezado.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        encabezado.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        encabezado.Style.Alignment.WrapText = true;
        encabezado.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        encabezado.Style.Border.OutsideBorderColor = XLColor.FromHtml(AzulPrincipal);
        hoja.Row(filaEncabezado).Height = 26;

        // Estilo tabla
        var rangoTabla = hoja.Range(filaEncabezado, colInicio, Math.Max(filaEncabezado, ultimaFilaDatos), colFinDatos);
        rangoTabla.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        rangoTabla.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        rangoTabla.Style.Border.OutsideBorderColor = XLColor.FromHtml(BordeSuave);
        rangoTabla.Style.Border.InsideBorderColor = XLColor.FromHtml(BordeSuave);
        rangoTabla.SetAutoFilter();

        for (int r = filaEncabezado + 1; r <= ultimaFilaDatos; r++)
        {
            if (((r - (filaEncabezado + 1)) % 2) == 1)
                hoja.Range(r, colInicio, r, colFinDatos).Style.Fill.BackgroundColor = XLColor.FromHtml(FilaAlternadaColor);
            hoja.Row(r).Height = 20;
            hoja.Row(r).Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        }

        for (int c = 0; c < tabla.Columnas.Length; c++)
        {
            var rangoCol = hoja.Range(filaEncabezado + 1, colInicio + c, Math.Max(filaEncabezado + 1, ultimaFilaTabla), colInicio + c);
            if (EsColumnaNumerica(tabla.Columnas[c]))
            {
                rangoCol.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                rangoCol.Style.Alignment.Indent = 1;
            }
            else
            {
                rangoCol.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
                rangoCol.Style.Alignment.WrapText = true;
                rangoCol.Style.Alignment.Indent = 1;
            }
        }

        AplicarBarrasDatosExcel(hoja, tabla, filaEncabezado, colInicio, ultimaFilaDatos);

        // Anchos (antes de gráficos para que el layout sea estable)
        AplicarAnchos(hoja, tabla, colInicio, colFin);
        hoja.Column(colFin + 1).Width = 2.5; // margen derecho visual

        // 5) Gráficos (layout + datos en hoja auxiliar) y 6) Observaciones
        int filaCursor = ultimaFilaTabla + 2;
        hoja.Row(ultimaFilaTabla + 1).Height = 10;
        var charts = new List<ExcelChartBuilder.ChartSpec>();
        filaCursor = EscribirGraficosExcel(hoja, libro, ctx, filaCursor, colInicio, colFin, charts);
        filaCursor++;
        hoja.Row(filaCursor - 1).Height = 10;
        filaCursor = EscribirObservacionesExcel(hoja, ctx, filaCursor, colInicio, colFin);

        // Presentación (sin paneles congelados)
        hoja.ShowGridLines = false;
        hoja.SheetView.View = XLSheetViewOptions.Normal;
        hoja.SheetView.ZoomScale = 90;
        hoja.SheetView.SplitRow = 0;
        hoja.SheetView.SplitColumn = 0;
        hoja.Cell("B3").SetActive();

        ConfigurarImpresion(hoja, tabla, filaCursor, colInicio, colFin, filaEncabezado);

        using var salida = new MemoryStream();
        libro.SaveAs(salida);
        var bytes = salida.ToArray();

        // Segunda etapa: gráficos nativos Open XML (sin volver a guardar con ClosedXML)
        bytes = ExcelChartBuilder.AplicarGraficos(bytes, hoja.Name, charts);
        return bytes;
    }


    // ========================= EXCEL HELPERS =========================

    private static int EscribirMetadatosExcel(IXLWorksheet hoja, ReporteContexto ctx, int fila, int colInicio, int colFin)
    {
        // Tres bloques: Generación / Filtros / Condiciones
        int ancho = colFin - colInicio + 1;
        int bloque = Math.Max(3, ancho / 3);
        int c1 = colInicio;
        int c1f = colInicio + bloque - 1;
        int c2 = c1f + 1;
        int c2f = c2 + bloque - 1;
        int c3 = c2f + 1;
        int c3f = colFin;
        if (c3 > c3f) { c3 = c3f; c2f = Math.Max(c2, c3 - 1); }

        void Bloque(int cIni, int cFin, string etiqueta, string valor)
        {
            var r = hoja.Range(fila, cIni, fila + 2, cFin);
            r.Merge();
            r.Style.Fill.BackgroundColor = XLColor.FromHtml(BlancoHumo);
            r.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            r.Style.Border.OutsideBorderColor = XLColor.FromHtml(BordeSuave);
            r.Style.Alignment.WrapText = true;
            r.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
            r.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
            r.Style.Alignment.Indent = 1;
            r.Style.Font.FontSize = 10;
            r.Style.Font.FontColor = XLColor.FromHtml(TextoPrincipal);
            hoja.Cell(fila, cIni).Value = etiqueta + "\n" + valor;
        }

        Bloque(c1, c1f, "Generación", $"Generado por: {ValorSeguro(ctx.Tabla.Usuario)}\nFecha de emisión: {ctx.Tabla.Fecha:dd/MM/yyyy}\nHora de emisión: {ctx.Tabla.Fecha:HH:mm}");
        Bloque(c2, c2f, "Filtros aplicados", ConstruirFiltrosExcel(ctx));
        Bloque(c3, c3f, "Condiciones", ctx.CondicionesExcel);

        hoja.Row(fila).Height = 16;
        hoja.Row(fila + 1).Height = 16;
        hoja.Row(fila + 2).Height = 18;
        return fila + 3;
    }

    private static string ConstruirFiltrosExcel(ReporteContexto ctx)
    {
        string raw = ValorSeguro(ctx.Tabla.Criterios, "Sin filtros aplicados.");
        if (ctx.EsInventario)
        {
            // Extrae valores dinámicos del criterio original para no hardcodear ni cambiar lógica.
            var mStock = System.Text.RegularExpressions.Regex.Match(raw, @"Stock\s*>=\s*(?<v>-?\d+)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            var mPrecio = System.Text.RegularExpressions.Regex.Match(raw, @"precio\s*<=\s*Bs\s*(?<v>[0-9\.,]+)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            string stock = mStock.Success ? mStock.Groups["v"].Value : "0";
            string precio = mPrecio.Success ? FormatearMoneda(ParseDecimalFlexible(mPrecio.Groups["v"].Value)) : "Bs 0,00";
            return $"Stock mínimo: >= {stock}.\nPrecio máximo: <= {precio}.";
        }

        if (ctx.EsVentas)
        {
            var mCant = System.Text.RegularExpressions.Regex.Match(raw, @"Cantidad por detalle\s*>\s*(?<v>\d+)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            var mCobro = System.Text.RegularExpressions.Regex.Match(raw, @"cobro:\s*(?<v>[^\.]+)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            string cantidad = mCant.Success ? mCant.Groups["v"].Value : "0";
            string cobro = mCobro.Success ? mCobro.Groups["v"].Value.Trim() : "Todos";
            return $"Medio de cobro: {cobro}.\nCantidad por detalle: > {cantidad}.";
        }

        return raw;
    }

    private static decimal ParseDecimalFlexible(string valor)
    {
        if (decimal.TryParse(valor, NumberStyles.Any, CultureInfo.InvariantCulture, out var inv)) return inv;
        if (decimal.TryParse(valor, NumberStyles.Any, CulturaBolivia, out var bo)) return bo;
        return 0m;
    }

    private static int EscribirKpisExcelTarjetas(IXLWorksheet hoja, ReporteContexto ctx, int fila, int colInicio, int colFin)
    {
        if (ctx.Kpis.Count == 0) return fila;

        var rangos = CalcularRangosKpi(hoja, colInicio, colFin, ctx.Kpis.Count);
        for (int i = 0; i < rangos.Count && i < ctx.Kpis.Count; i++)
        {
            var (cIni, cFin) = rangos[i];
            var kpi = ctx.Kpis[i];

            var etiqueta = hoja.Range(fila, cIni, fila, cFin);
            etiqueta.Merge();
            etiqueta.Style.Fill.BackgroundColor = XLColor.FromHtml(FondoIndicadores);
            etiqueta.Style.Font.FontSize = 10;
            etiqueta.Style.Font.Bold = true;
            etiqueta.Style.Font.FontColor = XLColor.FromHtml(TextoSecundario);
            etiqueta.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            etiqueta.Style.Border.OutsideBorderColor = XLColor.FromHtml(BordeSuave);
            etiqueta.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
            etiqueta.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            etiqueta.Style.Alignment.Indent = 1;
            etiqueta.Style.Alignment.WrapText = false;
            hoja.Cell(fila, cIni).Value = kpi.Etiqueta.ToUpperInvariant();

            var valor = hoja.Range(fila + 1, cIni, fila + 2, cFin);
            valor.Merge();
            valor.Style.Fill.BackgroundColor = XLColor.FromHtml(FondoIndicadores);
            valor.Style.Font.FontSize = kpi.EsMonetario ? 20 : 22;
            valor.Style.Font.Bold = true;
            valor.Style.Font.FontColor = XLColor.FromHtml(kpi.EsMonetario ? NegroCarbon : DoradoOscuro);
            valor.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            valor.Style.Border.OutsideBorderColor = XLColor.FromHtml(BordeSuave);
            valor.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
            valor.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            valor.Style.Alignment.Indent = 1;
            valor.Style.Alignment.WrapText = false;

            var celdaValor = hoja.Cell(fila + 1, cIni);
            celdaValor.Value = kpi.ValorNumerico;
            celdaValor.Style.NumberFormat.Format = kpi.FormatoExcel;
        }

        hoja.Row(fila).Height = 18;
        hoja.Row(fila + 1).Height = 28;
        hoja.Row(fila + 2).Height = 8;
        return fila + 3;
    }

        private static List<(int Inicio, int Fin)> CalcularRangosKpi(IXLWorksheet hoja, int colInicio, int colFin, int n)
    {
        var resultado = new List<(int Inicio, int Fin)>();
        if (n <= 0) return resultado;

        var cols = Enumerable.Range(colInicio, colFin - colInicio + 1)
            .Select(c => new { Col = c, Ancho = Math.Max(1.0, hoja.Column(c).Width) })
            .ToList();
        double anchoTotal = cols.Sum(x => x.Ancho);
        double objetivo = anchoTotal / n;

        List<(int, int)>? mejor = null;
        double mejorScore = double.MaxValue;

        void Probar(int idx, int tarjetasRestantes, List<(int, int)> actual)
        {
            if (tarjetasRestantes == 1)
            {
                var candidato = new List<(int, int)>(actual) { (cols[idx].Col, cols[^1].Col) };
                double score = candidato.Select(r => Math.Abs(cols.Where(c => c.Col >= r.Item1 && c.Col <= r.Item2).Sum(c => c.Ancho) - objetivo)).Max();
                if (score < mejorScore) { mejorScore = score; mejor = candidato; }
                return;
            }

            for (int j = idx; j <= cols.Count - tarjetasRestantes; j++)
            {
                var nuevo = new List<(int, int)>(actual) { (cols[idx].Col, cols[j].Col) };
                Probar(j + 1, tarjetasRestantes - 1, nuevo);
            }
        }

        Probar(0, n, new List<(int, int)>());
        if (mejor == null) return new List<(int Inicio, int Fin)> { (colInicio, colFin) };
        return mejor.Select(x => (x.Item1, x.Item2)).ToList();
    }

    private static int EscribirGraficosExcel(IXLWorksheet hoja, XLWorkbook libro, ReporteContexto ctx, int filaInicio, int colInicio, int colFin, List<ExcelChartBuilder.ChartSpec> charts)
    {
        if (ctx.Tabla.Filas.Count == 0) return filaInicio;

        var datos = ObtenerHojaDatos(libro);

        if (ctx.EsVentas)
        {
            hoja.Cell(filaInicio, colInicio).Value = "Distribución de ingresos por producto";
            var t = hoja.Range(filaInicio, colInicio, filaInicio, colFin);
            t.Merge();
            EstiloBloque(t, BlancoPuro, DoradoOscuro, 12, true, XLAlignmentHorizontalValues.Left);
            t.Style.Alignment.Indent = 1;
            hoja.Row(filaInicio).Height = 22;
            int filaChartTop = filaInicio + 1;

            int filasChart = 18;
            for (int r = filaChartTop; r < filaChartTop + filasChart; r++) hoja.Row(r).Height = 18;

            var items = PrepararDistribucionVentas(ctx);
            EscribirTablaDatos(datos, 1, "Producto", "Recaudado (Bs)", items.Select(i => (i.Etiqueta, (double)i.Valor, "\"Bs\" #,##0.00")).ToList(), "0.00\" %\"");
            int startRow = 2;
            int endRow = startRow + Math.Max(1, items.Count) - 1;
            if (items.Count == 0) endRow = startRow;

            string catRange = $"'{datos.Name}'!$A${startRow}:$A${Math.Max(startRow, endRow)}";
            string valRange = $"'{datos.Name}'!$B${startRow}:$B${Math.Max(startRow, endRow)}";
            uint[] colores = items.Select((_, i) => HexToUint(PaletaGrafico[i % PaletaGrafico.Length])).ToArray();
            var series = new ExcelChartBuilder.ChartSeries("Recaudación", catRange, valRange, colores);

            int totalCols = colFin - colInicio + 1;
            int chartCols = Math.Max(6, Math.Min(totalCols - 1, 8));
            int fromCol = colInicio - 1 + Math.Max(0, (totalCols - chartCols) / 2);
            int toCol = Math.Min(colFin, fromCol + chartCols);

            charts.Add(new ExcelChartBuilder.ChartSpec(
                "Distribución de ingresos por producto",
                ExcelChartBuilder.ChartKind.Doughnut,
                [series],
                FromCol: fromCol, FromColOffset: 0, FromRow: filaChartTop - 1, FromRowOffset: 0,
                ToCol: toCol, ToColOffset: 0, ToRow: filaChartTop - 1 + filasChart, ToRowOffset: 0,
                ShowPercentLabels: true, ShowValueLabels: false, ShowCategoryNameInLabels: false,
                CurrencyValues: true, ValueNumberFormat: "\"Bs\" #,##0.00"));

            return filaChartTop + filasChart;
        }

        if (ctx.EsInventario)
        {
            hoja.Cell(filaInicio, colInicio).Value = "Distribución de precios";
            var t = hoja.Range(filaInicio, colInicio, filaInicio, colFin);
            t.Merge();
            EstiloBloque(t, BlancoPuro, DoradoOscuro, 12, true, XLAlignmentHorizontalValues.Left);
            t.Style.Alignment.Indent = 1;
            hoja.Row(filaInicio).Height = 20;
            filaInicio++;

            string[] etiquetas = ["Precio mínimo", "Precio promedio", "Precio máximo"];
            decimal[] valores = [ctx.PrecioMinimo, ctx.PrecioPromedio, ctx.PrecioMaximo];
            var rangosPrecio = CalcularRangosKpi(hoja, colInicio, colFin, 3);
            for (int i = 0; i < 3 && i < rangosPrecio.Count; i++)
            {
                var (cIni, cFinB) = rangosPrecio[i];
                var lbl = hoja.Range(filaInicio, cIni, filaInicio, cFinB);
                lbl.Merge();
                lbl.Style.Fill.BackgroundColor = XLColor.FromHtml(FondoIndicadores);
                lbl.Style.Font.Bold = true;
                lbl.Style.Font.FontSize = 10;
                lbl.Style.Font.FontColor = XLColor.FromHtml(TextoSecundario);
                lbl.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                lbl.Style.Border.OutsideBorderColor = XLColor.FromHtml(BordeSuave);
                lbl.Style.Alignment.Indent = 1;
                lbl.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                hoja.Cell(filaInicio, cIni).Value = etiquetas[i];

                var val = hoja.Range(filaInicio + 1, cIni, filaInicio + 1, cFinB);
                val.Merge();
                val.Style.Fill.BackgroundColor = XLColor.FromHtml(FondoIndicadores);
                val.Style.Font.Bold = true;
                val.Style.Font.FontSize = 14;
                val.Style.Font.FontColor = XLColor.FromHtml(AzulPrincipal);
                val.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                val.Style.Border.OutsideBorderColor = XLColor.FromHtml(BordeSuave);
                val.Style.Alignment.Indent = 1;
                val.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                val.Style.Alignment.WrapText = false;
                hoja.Cell(filaInicio + 1, cIni).Value = (double)valores[i];
                hoja.Cell(filaInicio + 1, cIni).Style.NumberFormat.Format = "\"Bs\" #,##0.00";
            }
            hoja.Row(filaInicio).Height = 16;
            hoja.Row(filaInicio + 1).Height = 24;
            filaInicio += 3;

            int filaChartTop = filaInicio;
            int filasChart = 16;
            for (int r = filaChartTop; r < filaChartTop + filasChart; r++) hoja.Row(r).Height = 18;

            int mid = colInicio + (colFin - colInicio) / 2;

            var catItems = ctx.ExistenciasPorCategoria.Take(10).ToList();
            int catStart = 2;
            EscribirTablaDatos(datos, 4, "Categoría", "Unidades disponibles", catItems.Select(i => (i.Etiqueta, (double)i.Valor, "0")).ToList(), "0");
            int catEnd = catStart + Math.Max(1, catItems.Count) - 1;
            charts.Add(new ExcelChartBuilder.ChartSpec(
                "Existencias por categoría",
                ExcelChartBuilder.ChartKind.HorizontalBar,
                [new ExcelChartBuilder.ChartSeries("Unidades disponibles", $"'{datos.Name}'!$D${catStart}:$D${catEnd}", $"'{datos.Name}'!$E${catStart}:$E${catEnd}")],
                FromCol: colInicio - 1, FromColOffset: 0, FromRow: filaChartTop - 1, FromRowOffset: 0,
                ToCol: mid, ToColOffset: 0, ToRow: filaChartTop - 1 + filasChart, ToRowOffset: 0,
                ShowPercentLabels: false, ShowValueLabels: true, CurrencyValues: false, ValueNumberFormat: "0",
                SeriesRgb: "35658A"));

            var valItems = ctx.ValorComercialPorProducto.Take(8).ToList();
            int valStart = 2;
            EscribirTablaDatos(datos, 7, "Producto", "Valor comercial (Bs)", valItems.Select(i => (i.Etiqueta, (double)i.Valor, "\"Bs\" #,##0.00")).ToList(), "\"Bs\" #,##0.00");
            int valEnd = valStart + Math.Max(1, valItems.Count) - 1;
            charts.Add(new ExcelChartBuilder.ChartSpec(
                "Valor comercial por producto",
                ExcelChartBuilder.ChartKind.HorizontalBar,
                [new ExcelChartBuilder.ChartSeries("Valor comercial", $"'{datos.Name}'!$G${valStart}:$G${valEnd}", $"'{datos.Name}'!$H${valStart}:$H${valEnd}")],
                FromCol: mid, FromColOffset: 0, FromRow: filaChartTop - 1, FromRowOffset: 0,
                ToCol: colFin, ToColOffset: 0, ToRow: filaChartTop - 1 + filasChart, ToRowOffset: 0,
                ShowPercentLabels: false, ShowValueLabels: true, CurrencyValues: true, ValueNumberFormat: "\"Bs\" #,##0.00",
                SeriesRgb: "487CA5"));

            return filaChartTop + filasChart;
        }

        return filaInicio;
    }

    private static IXLWorksheet ObtenerHojaDatos(XLWorkbook libro)
    {
        const string nombre = "ChartData";
        var existente = libro.Worksheets.FirstOrDefault(w => string.Equals(w.Name, nombre, StringComparison.OrdinalIgnoreCase));
        var hoja = existente ?? libro.Worksheets.Add(nombre);
        hoja.Visibility = XLWorksheetVisibility.VeryHidden;
        return hoja;
    }

    private static void EscribirTablaDatos(IXLWorksheet datos, int colEtiqueta, string tituloEtiqueta, string tituloValor, IList<(string Etiqueta, double Valor, string Formato)> items, string formatoValor)
    {
        datos.Cell(1, colEtiqueta).Value = tituloEtiqueta;
        datos.Cell(1, colEtiqueta + 1).Value = tituloValor;
        datos.Cell(1, colEtiqueta).Style.Font.Bold = true;
        datos.Cell(1, colEtiqueta + 1).Style.Font.Bold = true;

        if (items.Count == 0)
        {
            datos.Cell(2, colEtiqueta).Value = "Sin datos";
            datos.Cell(2, colEtiqueta + 1).Value = 0d;
            datos.Cell(2, colEtiqueta + 1).Style.NumberFormat.Format = formatoValor;
            return;
        }

        for (int i = 0; i < items.Count; i++)
        {
            int row = 2 + i;
            datos.Cell(row, colEtiqueta).Value = items[i].Etiqueta;
            datos.Cell(row, colEtiqueta + 1).Value = items[i].Valor;
            datos.Cell(row, colEtiqueta + 1).Style.NumberFormat.Format = items[i].Formato;
        }
    }

    private static List<GraficoItem> PrepararDistribucionVentas(ReporteContexto ctx) => ctx.DistribucionIngresos.ToList();

    private static uint HexToUint(string hex)
    {
        hex = hex.Trim().TrimStart('#');
        if (hex.Length == 6 && uint.TryParse(hex, System.Globalization.NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var rgb))
            return rgb;
        return 0x35658A;
    }

    private static void AplicarBarrasDatosExcel(IXLWorksheet hoja, TablaReporte tabla, int filaEncabezado, int colInicio, int ultimaFilaDatos)
    {
        if (tabla.Filas.Count == 0) return;
        for (int c = 0; c < tabla.Columnas.Length; c++)
        {
            string col = tabla.Columnas[c];
            bool esParticipacion = EsColumnaParticipacion(col);
            bool esStock = EsColumnaStock(col);
            if (!esParticipacion && !esStock) continue;

            var rango = hoja.Range(filaEncabezado + 1, colInicio + c, ultimaFilaDatos, colInicio + c);
            try
            {
                rango.AddConditionalFormat().DataBar(XLColor.FromHtml(esParticipacion ? AmarilloDorado : DoradoOscuro));
            }
            catch { }
        }
    }

    private static void ConfigurarImpresion(IXLWorksheet hoja, TablaReporte tabla, int ultimaFilaUsada, int colInicio, int colFin, int filaEncabezado)
    {
        try
        {
            hoja.PageSetup.PaperSize = XLPaperSize.A4Paper;
            hoja.PageSetup.PageOrientation = XLPageOrientation.Landscape;
            hoja.PageSetup.Margins.Top = 0.4;
            hoja.PageSetup.Margins.Bottom = 0.4;
            hoja.PageSetup.Margins.Left = 0.35;
            hoja.PageSetup.Margins.Right = 0.35;
            hoja.PageSetup.Margins.Header = 0.2;
            hoja.PageSetup.Margins.Footer = 0.2;
            hoja.PageSetup.CenterHorizontally = true;
            hoja.PageSetup.FitToPages(1, 0);
            hoja.PageSetup.SetRowsToRepeatAtTop(filaEncabezado, filaEncabezado);
            hoja.PageSetup.Footer.Right.AddText("Página &P de &N");
            hoja.PageSetup.Footer.Left.AddText($"{Empresa} - {tabla.Titulo}");
            hoja.PageSetup.PrintAreas.Clear();
            hoja.PageSetup.PrintAreas.Add(1, colInicio, Math.Max(ultimaFilaUsada, filaEncabezado), colFin);
            hoja.SheetView.View = XLSheetViewOptions.Normal;
            hoja.SheetView.ZoomScale = 90;
        }
        catch { }
    }

    private static void EstiloBloque(IXLRange rango, string fondo, string texto, double tamano, bool negrita, XLAlignmentHorizontalValues alineacion)
    {
        rango.Style.Fill.BackgroundColor = XLColor.FromHtml(fondo);
        rango.Style.Font.FontColor = XLColor.FromHtml(texto);
        rango.Style.Font.FontSize = tamano;
        rango.Style.Font.Bold = negrita;
        rango.Style.Alignment.Horizontal = alineacion;
        rango.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
    }

    private static void AplicarMeta(IXLRange rango)
    {
        rango.Style.Font.FontSize = 9;
        rango.Style.Font.FontColor = XLColor.FromHtml(TextoPrincipal);
        rango.Style.Fill.BackgroundColor = XLColor.FromHtml(BlancoHumo);
        rango.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        rango.Style.Border.OutsideBorderColor = XLColor.FromHtml(BordeSuave);
        rango.Style.Alignment.WrapText = true;
        rango.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
    }

    private static void EscribirCelda(IXLCell celda, object valor, string columna)
    {
        switch (valor)
        {
            case int entero:
                celda.Value = entero;
                celda.Style.NumberFormat.Format = "0";
                break;
            case decimal numero:
                celda.Value = (double)numero;
                celda.Style.NumberFormat.Format = FormatoExcelNumero(columna);
                break;
            case double numero:
                celda.Value = numero;
                celda.Style.NumberFormat.Format = FormatoExcelNumero(columna);
                break;
            default:
                celda.Value = valor?.ToString() ?? string.Empty;
                break;
        }
    }

    private static void AplicarAnchos(IXLWorksheet hoja, TablaReporte tabla, int colInicio, int colFin)
    {
        var anchos = new List<double>();
        for (int c = colInicio; c <= colFin; c++)
        {
            int idx = c - colInicio;
            string col = idx >= 0 && idx < tabla.Columnas.Length ? tabla.Columnas[idx] : "";
            anchos.Add(AnchoExcel(col));
        }

        double total = anchos.Sum();
        double objetivo = tabla.Columnas.Length >= 7 ? 118 : 96;
        if (total > 0 && Math.Abs(total - objetivo) > 1)
        {
            double factor = Math.Clamp(objetivo / total, 0.85, 1.35);
            for (int i = 0; i < anchos.Count; i++) anchos[i] = Math.Round(anchos[i] * factor, 2);
        }

        // Ajuste para que los KPI (3 o 4 tarjetas) queden visualmente equilibrados.
        int nKpis = EsVentas(tabla) ? 3 : (EsInventario(tabla) ? 4 : 0);
        if (nKpis > 0 && anchos.Count >= nKpis)
        {
            var grupos = MejorParticion(anchos, nKpis);
            double objetivoGrupo = anchos.Sum() / nKpis;
            var ajustados = new List<double>(new double[anchos.Count]);
            foreach (var g in grupos)
            {
                double suma = g.Sum(i => anchos[i]);
                if (suma <= 0) continue;
                double f = Math.Clamp(objetivoGrupo / suma, 0.72, 1.45);
                foreach (var i in g) ajustados[i] = Math.Max(10, Math.Round(anchos[i] * f, 2));
            }
            double total2 = ajustados.Sum();
            if (total2 > 0)
            {
                double f2 = anchos.Sum() / total2;
                for (int i = 0; i < ajustados.Count; i++) ajustados[i] = Math.Round(ajustados[i] * f2, 2);
            }
            anchos = ajustados;
        }

        for (int i = 0; i < anchos.Count; i++)
            hoja.Column(colInicio + i).Width = Math.Max(10, anchos[i]);
    }

    private static List<List<int>> MejorParticion(List<double> anchos, int n)
    {
        List<List<int>> mejor = new() { Enumerable.Range(0, anchos.Count).ToList() };
        double mejorScore = double.MaxValue;
        double objetivo = anchos.Sum() / n;

        void Probar(int idx, int restantes, List<List<int>> actual)
        {
            if (restantes == 1)
            {
                var g = Enumerable.Range(idx, anchos.Count - idx).ToList();
                var candidato = actual.Concat(new[] { g }).ToList();
                double score = candidato.Select(gr => Math.Abs(gr.Sum(i => anchos[i]) - objetivo)).Max();
                if (score < mejorScore) { mejorScore = score; mejor = candidato; }
                return;
            }
            for (int j = idx; j <= anchos.Count - restantes; j++)
            {
                var g = Enumerable.Range(idx, j - idx + 1).ToList();
                var nuevo = actual.Concat(new[] { g }).ToList();
                Probar(j + 1, restantes - 1, nuevo);
            }
        }

        Probar(0, n, new List<List<int>>());
        return mejor;
    }

    private static int EscribirObservacionesExcel(IXLWorksheet hoja, ReporteContexto ctx, int filaInicio, int colInicio, int colFin)
    {
        if (ctx.Observaciones.Count == 0) return filaInicio;
        hoja.Cell(filaInicio, colInicio).Value = "Observaciones";
        var t = hoja.Range(filaInicio, colInicio, filaInicio, colFin);
        t.Merge();
        EstiloBloque(t, BlancoHumo, DoradoOscuro, 10, true, XLAlignmentHorizontalValues.Left);
        t.Style.Alignment.Indent = 1;
        filaInicio++;
        foreach (var obs in ctx.Observaciones)
        {
            hoja.Cell(filaInicio, colInicio).Value = "• " + obs;
            var r = hoja.Range(filaInicio, colInicio, filaInicio, colFin);
            r.Merge();
            r.Style.Font.FontSize = 9;
            r.Style.Font.FontColor = XLColor.FromHtml(TextoSecundario);
            r.Style.Alignment.WrapText = true;
            r.Style.Alignment.Indent = 1;
            r.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
            hoja.Row(filaInicio).Height = 16;
            filaInicio++;
        }
        return filaInicio;
    }

    // ========================= PDF =========================

    private static void EncabezadoPdf(IContainer container, ReporteContexto ctx)
    {
        container.Column(col =>
        {
            col.Item().Background(AzulPrincipal).Padding(12).Row(row =>
            {
                row.RelativeItem().Column(c =>
                {
                    c.Item().Text($"{Empresa} | {Sistema}").Bold().FontSize(15).FontColor(NegroCarbon);
                    c.Item().PaddingTop(2).Text(ctx.Titulo).Bold().FontSize(12).FontColor("#3A3A3A");
                    c.Item().Text(ctx.Subtitulo).FontSize(9).FontColor(DoradoOscuro);
                });
                row.ConstantItem(180).AlignRight().AlignMiddle().Column(c =>
                {
                    c.Item().AlignRight().Text("Documento empresarial").FontSize(8).FontColor(DoradoOscuro);
                    c.Item().AlignRight().Text(ctx.Tabla.Fecha.ToString("dd/MM/yyyy HH:mm")).FontSize(9).FontColor(NegroCarbon).SemiBold();
                });
            });

            col.Item().PaddingTop(8).Border(1).BorderColor(BordeSuave).Background(Colors.White).Padding(8).Row(row =>
            {
                row.RelativeItem().Column(c =>
                {
                    c.Item().Text(t => { t.Span("Generado por: ").SemiBold().FontColor(TextoSecundario); t.Span(ValorSeguro(ctx.Tabla.Usuario)); });
                    c.Item().Text(t => { t.Span("Fecha de emisión: ").SemiBold().FontColor(TextoSecundario); t.Span(ctx.Tabla.Fecha.ToString("dd/MM/yyyy")); });
                    c.Item().Text(t => { t.Span("Hora de emisión: ").SemiBold().FontColor(TextoSecundario); t.Span(ctx.Tabla.Fecha.ToString("HH:mm")); });
                });
                row.RelativeItem().Column(c =>
                {
                    c.Item().Text(t => { t.Span("Filtros aplicados: ").SemiBold().FontColor(TextoSecundario); t.Span(ValorSeguro(ctx.Tabla.Criterios, "Sin filtros aplicados.")); });
                    c.Item().Text(t => { t.Span("Condiciones aplicadas: ").SemiBold().FontColor(TextoSecundario); t.Span(ctx.Condiciones); });
                    c.Item().Text(t => { t.Span("Zona horaria: ").SemiBold().FontColor(TextoSecundario); t.Span(ZonaHorariaTexto); });
                });
            });
            col.Item().PaddingTop(6);
        });
    }

    private static void ContenidoPdf(IContainer container, ReporteContexto ctx)
    {
        container.Column(col =>
        {
            col.Spacing(8);
            col.Item().Element(c => KpisPdf(c, ctx)); // KPIs antes de la tabla
            col.Item().Element(c => TablaPdf(c, ctx));

            if (ctx.Tabla.Filas.Count > 0)
            {
                col.Item().Element(c => GraficosPdf(c, ctx));
                col.Item().Element(c => ObservacionesPdf(c, ctx));
            }
            else
            {
                col.Item().Border(1).BorderColor(BordeSuave).Background(BlancoHumo).Padding(10)
                    .Text("No se encontraron registros con los criterios seleccionados. Ajuste los filtros para obtener resultados.")
                    .FontColor(TextoSecundario).Italic();
            }
        });
    }

    private static void KpisPdf(IContainer container, ReporteContexto ctx)
    {
        container.Row(row =>
        {
            row.Spacing(8);
            foreach (var kpi in ctx.Kpis)
            {
                row.RelativeItem().Background(FondoIndicadores).Border(1).BorderColor(BordeSuave).Padding(10).MinHeight(58).Column(c =>
                {
                    c.Item().Text(kpi.Etiqueta.ToUpperInvariant()).FontSize(7.5f).SemiBold().FontColor(TextoSecundario);
                    c.Item().PaddingTop(5).Text(kpi.ValorTexto).FontSize(18).Bold().FontColor(kpi.EsMonetario ? NegroCarbon : DoradoOscuro);
                    if (!string.IsNullOrWhiteSpace(kpi.Detalle))
                        c.Item().PaddingTop(2).Text(kpi.Detalle).FontSize(7).FontColor(TextoSecundario);
                });
            }
        });
    }

    private static void TablaPdf(IContainer container, ReporteContexto ctx)
    {
        var tabla = ctx.Tabla;
        container.Column(col =>
        {
            col.Item().Text("Detalle del reporte").SemiBold().FontSize(10).FontColor(DoradoOscuro);
            col.Item().PaddingTop(4).Table(t =>
            {
                t.ColumnsDefinition(c =>
                {
                    foreach (string columna in tabla.Columnas)
                        c.RelativeColumn(AnchoColumna(columna));
                });

                t.Header(h =>
                {
                    foreach (string columna in tabla.Columnas)
                    {
                        h.Cell().Background(AzulPrincipal).Border(0.5f).BorderColor(DoradoOscuro)
                            .PaddingVertical(6).PaddingHorizontal(4)
                            .DefaultTextStyle(x => x.FontColor(NegroCarbon).FontSize(8).SemiBold())
                            .AlignMiddle().AlignCenter().Text(columna);
                    }
                });

                if (tabla.Filas.Count == 0)
                {
                    t.Cell().ColumnSpan((uint)Math.Max(1, tabla.Columnas.Length)).Border(0.5f).BorderColor(BordeSuave)
                        .Padding(14).AlignCenter().Text("No se encontraron registros con los criterios seleccionados.").Italic().FontColor(TextoSecundario);
                    return;
                }

                for (int i = 0; i < tabla.Filas.Count; i++)
                {
                    string fondo = i % 2 == 0 ? "#FFFFFF" : FilaAlternadaColor;
                    var fila = tabla.Filas[i];
                    for (int c = 0; c < tabla.Columnas.Length; c++)
                    {
                        object valor = c < fila.Length ? fila[c] : "";
                        string columna = tabla.Columnas[c];
                        bool numero = EsNumero(valor);
                        var celda = t.Cell().Background(fondo).BorderBottom(0.5f).BorderColor(BordeSuave)
                            .PaddingVertical(4).PaddingHorizontal(4).AlignMiddle();

                        if (ctx.EsVentas && EsColumnaParticipacion(columna) && valor is decimal p)
                            celda.Element(e => BarraParticipacionPdf(e, p, fondo));
                        else if (ctx.EsInventario && EsColumnaStock(columna) && valor is int stock)
                            celda.Element(e => BarraStockPdf(e, stock, ctx.MaxStock, fondo));
                        else if (numero)
                            celda.AlignRight().AlignMiddle().DefaultTextStyle(x => x.FontSize(8).FontColor(TextoPrincipal)).Text(FormatearValor(valor, columna));
                        else
                            celda.AlignLeft().AlignMiddle().DefaultTextStyle(x => x.FontSize(8).FontColor(TextoPrincipal)).Text(FormatearValor(valor, columna));
                    }
                }

                if (ctx.Totales.Count > 0)
                {
                    for (int c = 0; c < tabla.Columnas.Length; c++)
                    {
                        var celda = t.Cell().Background("#FEF3C7").BorderTop(1).BorderColor(AzulPrincipal)
                            .PaddingVertical(5).PaddingHorizontal(4).AlignMiddle();
                        if (ctx.Totales.TryGetValue(c, out var total))
                        {
                            string txt = total.EsTexto ? (total.Texto ?? "") : FormatearNumero(total.Numero, total.FormatoPdf, total.EsMoneda);
                            var texto = (total.EsTexto && c == 0) ? celda.AlignLeft().AlignMiddle() : celda.AlignRight().AlignMiddle();
                            texto.DefaultTextStyle(x => x.FontSize(8).Bold().FontColor(AzulPrincipal)).Text(txt);
                        }
                        else if (c == 0)
                        {
                            celda.AlignLeft().AlignMiddle().DefaultTextStyle(x => x.FontSize(8).Bold().FontColor(AzulPrincipal)).Text("TOTAL GENERAL");
                        }
                        else
                        {
                            celda.Text("");
                        }
                    }
                }
            });
        });
    }

    private static void BarraParticipacionPdf(IContainer container, decimal porcentaje, string fondo)
    {
        container.Background(fondo).PaddingVertical(2).Column(col =>
        {
            col.Item().AlignRight().Text(FormatearPorcentaje(porcentaje)).FontSize(8).FontColor(TextoPrincipal);
            col.Item().PaddingTop(2).Height(5).Background("#FDE68A").Row(row =>
            {
                float ancho = (float)Math.Clamp((double)porcentaje, 0, 100);
                if (ancho > 0) row.RelativeItem(ancho).Background(AzulComplementario);
                float resto = 100 - ancho;
                if (resto > 0) row.RelativeItem(resto);
            });
        });
    }

    private static void BarraStockPdf(IContainer container, int stock, int maxStock, string fondo)
    {
        container.Background(fondo).PaddingVertical(2).Column(col =>
        {
            col.Item().AlignRight().Text(stock.ToString("N0", CulturaBolivia)).FontSize(8).FontColor(TextoPrincipal);
            col.Item().PaddingTop(2).Height(5).Background("#FDE68A").Row(row =>
            {
                float ancho = maxStock <= 0 ? 0 : (float)Math.Clamp(stock * 100d / maxStock, 0, 100);
                if (ancho > 0) row.RelativeItem(ancho).Background(AzulSecundario);
                float resto = 100 - ancho;
                if (resto > 0) row.RelativeItem(resto);
            });
        });
    }

    private static void GraficosPdf(IContainer container, ReporteContexto ctx)
    {
        if (ctx.EsVentas)
        {
            container.Column(col =>
            {
                col.Item().Text("Distribución de ingresos por producto").SemiBold().FontSize(10).FontColor(AzulPrincipal);
                col.Item().PaddingTop(4).Border(1).BorderColor(BordeSuave).Padding(10).Row(row =>
                {
                    row.ConstantItem(210).Height(180).Svg(GenerarSvgDona(ctx.DistribucionIngresos, ctx.TotalRecaudacion));
                    row.RelativeItem().PaddingLeft(12).Column(leyenda =>
                    {
                        leyenda.Item().Text("Participación por producto").SemiBold().FontSize(9).FontColor(TextoPrincipal);
                        leyenda.Item().PaddingTop(6);
                        foreach (var item in ctx.DistribucionIngresos)
                        {
                            leyenda.Item().PaddingBottom(4).Row(r =>
                            {
                                r.ConstantItem(10).Height(10).Background(item.Color);
                                r.RelativeItem().PaddingLeft(6).Text($"{item.Etiqueta}: {FormatearMoneda(item.Valor)} ({FormatearPorcentaje(item.Porcentaje)})")
                                    .FontSize(8).FontColor(TextoPrincipal);
                            });
                        }
                    });
                });
            });
            return;
        }

        if (ctx.EsInventario)
        {
            container.Column(col =>
            {
                col.Spacing(8);
                col.Item().Row(row =>
                {
                    row.Spacing(10);
                    row.RelativeItem().Element(c => GraficoBarrasPdf(c, "Existencias por categoría", "Unidades disponibles por categoría", ctx.ExistenciasPorCategoria, false));
                    row.RelativeItem().Element(c => GraficoBarrasPdf(c, "Valor comercial por producto", "Valor comercial (precio de venta • stock)", ctx.ValorComercialPorProducto, true));
                });
                col.Item().Border(1).BorderColor(BordeSuave).Padding(8).Column(c =>
                {
                    c.Item().Text("Distribución de precios").SemiBold().FontSize(10).FontColor(AzulPrincipal);
                    c.Item().PaddingTop(6).Row(r =>
                    {
                        r.Spacing(8);
                        r.RelativeItem().Element(x => MiniKpiPdf(x, "Precio mínimo", FormatearMoneda(ctx.PrecioMinimo)));
                        r.RelativeItem().Element(x => MiniKpiPdf(x, "Precio promedio", FormatearMoneda(ctx.PrecioPromedio)));
                        r.RelativeItem().Element(x => MiniKpiPdf(x, "Precio máximo", FormatearMoneda(ctx.PrecioMaximo)));
                    });
                });
            });
        }
    }

    private static void MiniKpiPdf(IContainer container, string etiqueta, string valor)
    {
        container.Background(FondoIndicadores).Border(1).BorderColor(BordeSuave).Padding(8).Column(c =>
        {
            c.Item().Text(etiqueta).FontSize(8).FontColor(TextoSecundario).SemiBold();
            c.Item().PaddingTop(3).Text(valor).FontSize(12).FontColor(AzulPrincipal).Bold();
        });
    }

    private static void GraficoBarrasPdf(IContainer container, string titulo, string subtitulo, IReadOnlyList<GraficoItem> items, bool monetario)
    {
        container.Border(1).BorderColor(BordeSuave).Padding(8).Column(col =>
        {
            col.Item().Text(titulo).SemiBold().FontSize(10).FontColor(AzulPrincipal);
            col.Item().Text(subtitulo).FontSize(7).FontColor(TextoSecundario);
            col.Item().PaddingTop(6);
            if (items.Count == 0)
            {
                col.Item().Text("Sin datos para graficar.").FontSize(8).FontColor(TextoSecundario).Italic();
                return;
            }

            decimal max = items.Max(i => i.Valor);
            if (max <= 0) max = 1;
            foreach (var item in items.Take(8))
            {
                col.Item().PaddingBottom(4).Row(row =>
                {
                    row.ConstantItem(115).AlignMiddle().Text(item.Etiqueta).FontSize(7).FontColor(TextoPrincipal);
                    row.RelativeItem().PaddingHorizontal(4).AlignMiddle().Height(10).Background("#FEF3C7").Row(bar =>
                    {
                        float ancho = (float)Math.Clamp((double)(item.Valor / max * 100m), 0, 100);
                        if (ancho > 0) bar.RelativeItem(ancho).Background(item.Color);
                        float resto = 100 - ancho;
                        if (resto > 0) bar.RelativeItem(resto);
                    });
                    row.ConstantItem(75).AlignRight().AlignMiddle().Text(monetario ? FormatearMoneda(item.Valor) : item.Valor.ToString("N0", CulturaBolivia))
                        .FontSize(7).FontColor(TextoPrincipal).SemiBold();
                });
            }
        });
    }

    private static void ObservacionesPdf(IContainer container, ReporteContexto ctx)
    {
        container.Border(1).BorderColor(BordeSuave).Background(BlancoHumo).Padding(8).Column(col =>
        {
            col.Item().Text("Observaciones").SemiBold().FontSize(9).FontColor(DoradoOscuro);
            col.Item().PaddingTop(4);
            foreach (var obs in ctx.Observaciones)
                col.Item().PaddingBottom(2).Text($"• {obs}").FontSize(7.5f).FontColor(TextoSecundario);
        });
    }

    private static void PiePdf(IContainer container, ReporteContexto ctx)
    {
        container.Column(col =>
        {
            col.Item().LineHorizontal(0.5f).LineColor(BordeSuave);
            col.Item().PaddingTop(4).Row(row =>
            {
                row.RelativeItem().Text($"{Empresa} | {ctx.Titulo} | Generado el {ctx.Tabla.Fecha:dd/MM/yyyy HH:mm} ({ZonaHorariaTexto})")
                    .FontSize(7).FontColor(TextoSecundario);
                row.ConstantItem(120).AlignRight().Text(text =>
                {
                    text.DefaultTextStyle(x => x.FontSize(7).FontColor(TextoSecundario));
                    text.Span("Página ");
                    text.CurrentPageNumber();
                    text.Span(" de ");
                    text.TotalPages();
                });
            });
        });
    }


    private static double AnchoExcel(string columna)
    {
        string c = Normalizar(columna);
        if (c.Contains("descrip")) return 34;
        if (c.Contains("producto") || c.Contains("nombre")) return 28;
        if (c.Contains("marca") || c.Contains("categoria")) return 18;
        if (c.Contains("codigo")) return 14;
        if (c.Contains("stock") || c.Contains("cantidad")) return 13;
        if (c.Contains("particip")) return 16;
        if (c.Contains("precio") || c.Contains("recaud") || c.Contains("importe") || c.Contains("total")) return 16;
        return 14;
    }


    // ========================= CONTEXTO =========================

    private sealed record KpiItem(string Etiqueta, string ValorTexto, double ValorNumerico, string FormatoExcel, bool EsMonetario = false, bool EsEntero = false, string Detalle = "");
    private sealed record GraficoItem(string Etiqueta, decimal Valor, decimal Porcentaje, string Color);
    private sealed record TotalCelda(decimal Numero, string FormatoExcel, string FormatoPdf, bool EsMoneda = false, bool EsTexto = false, string? Texto = null);

    private sealed class ReporteContexto
    {
        public required TablaReporte Tabla { get; init; }
        public required string Titulo { get; init; }
        public required string Subtitulo { get; init; }
        public required string Condiciones { get; init; }
        public string CondicionesExcel { get; init; } = "";
        public required List<KpiItem> Kpis { get; init; }
        public required Dictionary<int, TotalCelda> Totales { get; init; }
        public required List<string> Observaciones { get; init; }
        public bool EsVentas { get; init; }
        public bool EsInventario { get; init; }
        public List<GraficoItem> DistribucionIngresos { get; init; } = [];
        public List<GraficoItem> ExistenciasPorCategoria { get; init; } = [];
        public List<GraficoItem> ValorComercialPorProducto { get; init; } = [];
        public int MaxStock { get; init; }
        public decimal PrecioMinimo { get; init; }
        public decimal PrecioPromedio { get; init; }
        public decimal PrecioMaximo { get; init; }
        public decimal TotalRecaudacion { get; init; }
    }

    private static ReporteContexto ConstruirContexto(TablaReporte tabla)
    {
        if (EsVentas(tabla)) return ConstruirContextoVentas(tabla);
        if (EsInventario(tabla)) return ConstruirContextoInventario(tabla);
        return ConstruirContextoGenerico(tabla);
    }

    private static ReporteContexto ConstruirContextoVentas(TablaReporte tabla)
    {
        var filas = tabla.Filas;
        int idxCantidad = IndiceColumna(tabla, "cantidad");
        int idxRecaudado = IndiceColumna(tabla, "recaud");
        int idxParticipacion = IndiceColumna(tabla, "particip");
        int idxProducto = IndiceColumna(tabla, "producto");

        int productos = filas.Count;
        int unidades = filas.Sum(f => ObtenerInt(f, idxCantidad));
        decimal recaudacion = filas.Sum(f => ObtenerDecimal(f, idxRecaudado));

        var kpis = new List<KpiItem>
        {
            new("Productos distintos", productos.ToString("N0", CulturaBolivia), productos, "0", false, true, "Productos incluidos en el reporte"),
            new("Unidades vendidas", unidades.ToString("N0", CulturaBolivia), unidades, "0", false, true, "Sumatoria de cantidades filtradas"),
            new("Recaudación neta", FormatearMoneda(recaudacion), (double)recaudacion, "\"Bs\" #,##0.00", true, false, "Importe neto total")
        };

        var totales = new Dictionary<int, TotalCelda>();
        if (idxCantidad >= 0) totales[idxCantidad] = new TotalCelda(unidades, "0", "N0");
        if (idxRecaudado >= 0) totales[idxRecaudado] = new TotalCelda(recaudacion, "\"Bs\" #,##0.00", "N2", EsMoneda: true);
        if (idxParticipacion >= 0)
        {
            decimal participacionTotal = recaudacion <= 0 ? 0m : Math.Round((filas.Sum(f => ObtenerDecimal(f, idxRecaudado)) / recaudacion) * 100m, 2);
            totales[idxParticipacion] = new TotalCelda(participacionTotal, "0.00\" %\"", "N2");
        }

        var items = filas.Select(f => new { Etiqueta = ObtenerTexto(f, idxProducto, "Producto"), Valor = ObtenerDecimal(f, idxRecaudado) })
            .OrderByDescending(x => x.Valor).ToList();
        decimal total = items.Sum(x => x.Valor);
        var distribucion = new List<GraficoItem>();
        int colorIdx = 0;
        foreach (var it in items.Take(6))
        {
            decimal pct = total <= 0 ? 0 : Math.Round(it.Valor / total * 100m, 2);
            distribucion.Add(new GraficoItem(it.Etiqueta, it.Valor, pct, PaletaGrafico[colorIdx % PaletaGrafico.Length]));
            colorIdx++;
        }
        if (items.Count > 6)
        {
            decimal valorResto = items.Skip(6).Sum(x => x.Valor);
            decimal pctResto = total <= 0 ? 0 : Math.Round(valorResto / total * 100m, 2);
            distribucion.Add(new GraficoItem("Otros", valorResto, pctResto, "#94A3B8"));
        }

        return new ReporteContexto
        {
            Tabla = tabla,
            Titulo = "Reporte de ventas por producto",
            Subtitulo = "Análisis de recaudación por medio de cobro.",
            Condiciones = "Únicamente ventas completadas y pagadas; se excluyen ventas anuladas; importes netos según la lógica existente.",
            CondicionesExcel = "Ventas completadas y pagadas.\nSe excluyen ventas anuladas.\nImportes netos de descuentos.",
            Kpis = kpis,
            Totales = totales,
            Observaciones =
            [
                "Únicamente ventas completadas y pagadas.",
                "Se excluyen ventas anuladas.",
                "Los importes son netos de descuentos, conforme a la lógica existente.",
                "Los porcentajes individuales pueden presentar diferencias por redondeo."
            ],
            EsVentas = true,
            DistribucionIngresos = distribucion,
            TotalRecaudacion = recaudacion
        };
    }

    private static ReporteContexto ConstruirContextoInventario(TablaReporte tabla)
    {
        var filas = tabla.Filas;
        int idxPrecio = IndiceColumna(tabla, "precio");
        int idxStock = IndiceColumna(tabla, "stock");
        int idxCategoria = IndiceColumna(tabla, "categoria");
        int idxProducto = IndiceColumna(tabla, "producto");

        int productos = filas.Count;
        int stockTotal = filas.Sum(f => ObtenerInt(f, idxStock));
        decimal precioPromedio = filas.Count == 0 ? 0 : Math.Round(filas.Average(f => ObtenerDecimal(f, idxPrecio)), 2);
        decimal precioMin = filas.Count == 0 ? 0 : filas.Min(f => ObtenerDecimal(f, idxPrecio));
        decimal precioMax = filas.Count == 0 ? 0 : filas.Max(f => ObtenerDecimal(f, idxPrecio));
        decimal valorComercial = filas.Sum(f => ObtenerDecimal(f, idxPrecio) * ObtenerInt(f, idxStock));
        int maxStock = filas.Count == 0 ? 0 : filas.Max(f => ObtenerInt(f, idxStock));

        var kpis = new List<KpiItem>
        {
            new("Productos encontrados", productos.ToString("N0", CulturaBolivia), productos, "0", false, true, "Productos que cumplen los criterios"),
            new("Stock disponible", stockTotal.ToString("N0", CulturaBolivia), stockTotal, "0", false, true, "Sumatoria del stock incluido"),
            new("Precio promedio", FormatearMoneda(precioPromedio), (double)precioPromedio, "\"Bs\" #,##0.00", true, false, "Media aritmética del precio unitario"),
            new("Valor comercial", FormatearMoneda(valorComercial), (double)valorComercial, "\"Bs\" #,##0.00", true, false, "Σ (precio unitario × stock)")
        };

        var totales = new Dictionary<int, TotalCelda>();
        if (idxProducto >= 0) totales[idxProducto] = new TotalCelda(0, "", "", EsTexto: true, Texto: $"{productos.ToString("N0", CulturaBolivia)} producto(s)");
        if (idxPrecio >= 0) totales[idxPrecio] = new TotalCelda(precioPromedio, "\"Bs\" #,##0.00", "N2", EsMoneda: true);
        if (idxStock >= 0) totales[idxStock] = new TotalCelda(stockTotal, "0", "N0");

        var porCategoria = filas
            .GroupBy(f => ValorSeguro(ObtenerTexto(f, idxCategoria, "Sin categoría"), "Sin categoría"))
            .Select(g => new { Etiqueta = g.Key, Valor = (decimal)g.Sum(f => ObtenerInt(f, idxStock)) })
            .OrderByDescending(x => x.Valor)
            .ToList();
        var existencias = new List<GraficoItem>();
        int ci = 0;
        foreach (var c in porCategoria)
        {
            decimal pct = stockTotal <= 0 ? 0 : Math.Round(c.Valor / stockTotal * 100m, 2);
            existencias.Add(new GraficoItem(c.Etiqueta, c.Valor, pct, PaletaGrafico[ci % PaletaGrafico.Length]));
            ci++;
        }

        var porProducto = filas.Select(f => new
        {
            Etiqueta = ObtenerTexto(f, idxProducto, "Producto"),
            Valor = ObtenerDecimal(f, idxPrecio) * ObtenerInt(f, idxStock)
        }).OrderByDescending(x => x.Valor).Take(8).ToList();
        var valorComercialItems = new List<GraficoItem>();
        int pi = 0;
        foreach (var p in porProducto)
        {
            decimal pct = valorComercial <= 0 ? 0 : Math.Round(p.Valor / valorComercial * 100m, 2);
            valorComercialItems.Add(new GraficoItem(p.Etiqueta, p.Valor, pct, PaletaGrafico[pi % PaletaGrafico.Length]));
            pi++;
        }

        return new ReporteContexto
        {
            Tabla = tabla,
            Titulo = "Reporte de inventario de productos",
            Subtitulo = "Disponibilidad de existencias y análisis de precios.",
            Condiciones = "Solo productos activos que cumplen los filtros seleccionados.",
            CondicionesExcel = "Solo productos activos, conforme a la lógica existente.",
            Kpis = kpis,
            Totales = totales,
            Observaciones =
            [
                "Se incluyen Únicamente productos que cumplen los filtros aplicados.",
                "Se consideran productos activos según la lógica existente.",
                "El valor comercial se calcula utilizando precios de venta y stock disponible.",
                "El valor comercial no representa costos de adquisición ni utilidades."
            ],
            EsInventario = true,
            ExistenciasPorCategoria = existencias,
            ValorComercialPorProducto = valorComercialItems,
            MaxStock = maxStock,
            PrecioMinimo = precioMin,
            PrecioPromedio = precioPromedio,
            PrecioMaximo = precioMax
        };
    }

    private static ReporteContexto ConstruirContextoGenerico(TablaReporte tabla)
    {
        return new ReporteContexto
        {
            Tabla = tabla,
            Titulo = tabla.Titulo,
            Subtitulo = "Reporte generado por el sistema.",
            Condiciones = ValorSeguro(tabla.Criterios, "Sin condiciones adicionales."),
            CondicionesExcel = ValorSeguro(tabla.Criterios, "Sin condiciones adicionales."),
            Kpis = [new KpiItem("Registros", tabla.Filas.Count.ToString("N0", CulturaBolivia), tabla.Filas.Count, "0", false, true, "Total de filas exportadas")],
            Totales = new Dictionary<int, TotalCelda>(),
            Observaciones = ["Reporte generado dinámicamente a partir de los datos del sistema."]
        };
    }

    // ========================= FORMATO / UTIL =========================

    private static bool EsVentas(TablaReporte tabla)
    {
        bool tieneCantidad = tabla.Columnas.Any(c => Normalizar(c).Contains("cantidad"));
        bool tieneRecaudado = tabla.Columnas.Any(c => Normalizar(c).Contains("recaud"));
        bool tieneParticipacion = tabla.Columnas.Any(c => Normalizar(c).Contains("particip"));
        return tieneCantidad && (tieneRecaudado || tieneParticipacion);
    }

    private static bool EsInventario(TablaReporte tabla)
    {
        bool tieneStock = tabla.Columnas.Any(c => Normalizar(c).Equals("stock"));
        bool tienePrecio = tabla.Columnas.Any(c => Normalizar(c).Contains("precio"));
        bool tieneCategoria = tabla.Columnas.Any(c => Normalizar(c).Contains("categoria"));
        return tieneStock && tienePrecio && tieneCategoria;
    }

    private static int IndiceColumna(TablaReporte tabla, string contieneNormalizado)
        => Array.FindIndex(tabla.Columnas, c => Normalizar(c).Contains(contieneNormalizado));

    private static bool EsColumnaParticipacion(string columna) => Normalizar(columna).Contains("particip");
    private static bool EsColumnaStock(string columna) => Normalizar(columna).Equals("stock");

    private static string ObtenerTexto(object[] fila, int indice, string fallback = "")
        => indice >= 0 && indice < fila.Length ? fila[indice]?.ToString() ?? fallback : fallback;

    private static int ObtenerInt(object[] fila, int indice)
    {
        if (indice < 0 || indice >= fila.Length) return 0;
        return fila[indice] switch
        {
            int i => i,
            long l => (int)l,
            decimal d => (int)d,
            double d => (int)d,
            _ => int.TryParse(fila[indice]?.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var v) ? v : 0
        };
    }

    private static decimal ObtenerDecimal(object[] fila, int indice)
    {
        if (indice < 0 || indice >= fila.Length) return 0m;
        return fila[indice] switch
        {
            decimal d => d,
            int i => i,
            long l => l,
            double d => (decimal)d,
            float f => (decimal)f,
            _ => decimal.TryParse(fila[indice]?.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var v) ? v : 0m
        };
    }

    private static string ValorSeguro(string? valor, string fallback = "Sin información")
        => string.IsNullOrWhiteSpace(valor) ? fallback : valor.Trim();

    private static string FormatearValor(object? valor, string columna) => valor switch
    {
        null => string.Empty,
        int entero => entero.ToString("N0", CulturaBolivia),
        long entero => entero.ToString("N0", CulturaBolivia),
        decimal numero when EsColumnaPorcentaje(columna) => FormatearPorcentaje(numero),
        decimal numero when EsColumnaMoneda(columna) => FormatearMoneda(numero),
        decimal numero => numero.ToString("N2", CulturaBolivia),
        double numero when EsColumnaMoneda(columna) => FormatearMoneda((decimal)numero),
        double numero => ((decimal)numero).ToString("N2", CulturaBolivia),
        _ => valor.ToString() ?? string.Empty
    };

    private static string FormatearNumero(decimal valor, string formato, bool moneda)
    {
        if (formato == "N0") return valor.ToString("N0", CulturaBolivia);
        if (moneda) return FormatearMoneda(valor);
        return valor.ToString("N2", CulturaBolivia);
    }

    private static string FormatearMoneda(decimal valor) => $"{Moneda} {valor.ToString("N2", CulturaBolivia)}";
    private static string FormatearPorcentaje(decimal valor) => $"{valor.ToString("N2", CulturaBolivia)} %";

    private static string FormatoExcelNumero(string columna)
    {
        if (EsColumnaPorcentaje(columna)) return "0.00\" %\"";
        if (EsColumnaMoneda(columna)) return "\"Bs\" #,##0.00";
        return "#,##0.00";
    }

    private static bool EsNumero(object? valor) => valor is int or long or decimal or double or float;

    private static bool EsColumnaMoneda(string columna)
    {
        string c = Normalizar(columna);
        return c.Contains("(bs)") || c.Contains("precio") || c.Contains("recaud") || c.Contains("importe") || c.Contains("valor comercial");
    }

    private static bool EsColumnaPorcentaje(string columna)
    {
        string c = Normalizar(columna);
        return c.Contains("particip") || c.Contains("%");
    }

    private static bool EsColumnaNumerica(string columna)
    {
        string c = Normalizar(columna);
        return EsColumnaMoneda(columna) || EsColumnaPorcentaje(columna) || c.Contains("stock") || c.Contains("cantidad") || c.Contains("unidades");
    }

    private static float AnchoColumna(string columna)
    {
        string c = Normalizar(columna);
        if (c.Contains("descrip")) return 2.8f;
        if (c.Contains("producto") || c.Contains("nombre")) return 2.0f;
        if (c.Contains("marca") || c.Contains("categoria")) return 1.4f;
        if (c.Contains("codigo")) return 1.0f;
        if (c.Contains("stock") || c.Contains("cantidad")) return 0.9f;
        if (c.Contains("particip")) return 1.2f;
        if (c.Contains("precio") || c.Contains("recaud") || c.Contains("importe") || c.Contains("total")) return 1.2f;
        return 1.2f;
    }

    private static string Normalizar(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return string.Empty;
        string normalized = texto.Normalize(NormalizationForm.FormD);
        var chars = normalized.Where(ch => CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark).ToArray();
        return new string(chars).Normalize(NormalizationForm.FormC).ToLowerInvariant();
    }

    private static CultureInfo CrearCulturaBolivia()
    {
        var cultura = (CultureInfo)CultureInfo.GetCultureInfo("es-BO").Clone();
        cultura.NumberFormat.NumberDecimalSeparator = ",";
        cultura.NumberFormat.NumberGroupSeparator = ".";
        cultura.NumberFormat.CurrencyDecimalSeparator = ",";
        cultura.NumberFormat.CurrencyGroupSeparator = ".";
        cultura.NumberFormat.CurrencySymbol = "Bs";
        return cultura;
    }

    private static string GenerarSvgDona(IReadOnlyList<GraficoItem> items, decimal total)
    {
        const double cx = 100;
        const double cy = 90;
        const double radio = 78;
        const double radioInterno = 48;
        var sb = new StringBuilder();
        sb.Append("<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 200 180'>");

        var validos = items.Where(i => i.Valor > 0).ToList();
        if (validos.Count == 0 || total <= 0)
        {
            sb.Append($"<circle cx='{F(cx)}' cy='{F(cy)}' r='{F(radio)}' fill='#FDE68A'/>");
            sb.Append($"<circle cx='{F(cx)}' cy='{F(cy)}' r='{F(radioInterno)}' fill='white'/>");
            sb.Append($"<text x='{F(cx)}' y='{F(cy)}' text-anchor='middle' font-size='10' fill='#64748B' font-family='Arial'>Sin datos</text>");
            sb.Append("</svg>");
            return sb.ToString();
        }

        double anguloInicio = -90;
        decimal suma = validos.Sum(v => v.Valor);
        foreach (var item in validos)
        {
            double proporcion = (double)(item.Valor / suma);
            double angulo = proporcion * 360.0;
            if (angulo <= 0) continue;
            double anguloFin = anguloInicio + angulo;
            if (angulo >= 359.999) anguloFin = anguloInicio + 359.999;
            sb.Append($"<path d='{ArcoDona(cx, cy, radio, radioInterno, anguloInicio, anguloFin)}' fill='{item.Color}' stroke='white' stroke-width='1'/>");
            anguloInicio = anguloFin;
        }

        sb.Append($"<circle cx='{F(cx)}' cy='{F(cy)}' r='{F(radioInterno)}' fill='white'/>");
        sb.Append($"<text x='{F(cx)}' y='{F(cy - 2)}' text-anchor='middle' font-size='8' fill='#64748B' font-family='Arial'>Total recaudado</text>");
        string totalTxt = System.Security.SecurityElement.Escape(FormatearMoneda(total));
        sb.Append($"<text x='{F(cx)}' y='{F(cy + 14)}' text-anchor='middle' font-size='10' font-weight='700' fill='#1B3955' font-family='Arial'>{totalTxt}</text>");
        sb.Append("</svg>");
        return sb.ToString();
    }

    private static string ArcoDona(double cx, double cy, double rExt, double rInt, double angInicio, double angFin)
    {
        var (x1, y1) = Punto(cx, cy, rExt, angInicio);
        var (x2, y2) = Punto(cx, cy, rExt, angFin);
        var (x3, y3) = Punto(cx, cy, rInt, angFin);
        var (x4, y4) = Punto(cx, cy, rInt, angInicio);
        int large = (angFin - angInicio) > 180 ? 1 : 0;
        return string.Create(CultureInfo.InvariantCulture,
            $"M {x1:0.###} {y1:0.###} A {rExt:0.###} {rExt:0.###} 0 {large} 1 {x2:0.###} {y2:0.###} L {x3:0.###} {y3:0.###} A {rInt:0.###} {rInt:0.###} 0 {large} 0 {x4:0.###} {y4:0.###} Z");
    }

    private static (double x, double y) Punto(double cx, double cy, double radio, double angGrados)
    {
        double rad = angGrados * Math.PI / 180.0;
        return (cx + radio * Math.Cos(rad), cy + radio * Math.Sin(rad));
    }

    private static string F(double v) => v.ToString("0.###", CultureInfo.InvariantCulture);
}
