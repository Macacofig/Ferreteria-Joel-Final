using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using A = DocumentFormat.OpenXml.Drawing;
using C = DocumentFormat.OpenXml.Drawing.Charts;
using Xdr = DocumentFormat.OpenXml.Drawing.Spreadsheet;

namespace MicroServicioReportes.Infraestructura.Implementaciones;

internal static class ExcelChartBuilder
{
    internal sealed record ChartSeries(string Name, string CategoriesRange, string ValuesRange, uint[]? PointColors = null);
    internal sealed record ChartSpec(
        string Title,
        ChartKind Kind,
        IReadOnlyList<ChartSeries> Series,
        int FromCol, int FromColOffset, int FromRow, int FromRowOffset,
        int ToCol, int ToColOffset, int ToRow, int ToRowOffset,
        bool ShowPercentLabels = false,
        bool ShowValueLabels = true,
        bool ShowCategoryNameInLabels = false,
        bool CurrencyValues = false,
        string? ValueNumberFormat = null,
        string? SeriesRgb = null);

    internal enum ChartKind { Doughnut, HorizontalBar }

    public static byte[] AplicarGraficos(byte[] xlsx, string hojaReporteNombre, IReadOnlyList<ChartSpec> charts)
    {
        if (charts.Count == 0) return xlsx;
        using var ms = new MemoryStream();
        ms.Write(xlsx, 0, xlsx.Length);
        ms.Position = 0;

        using (var doc = SpreadsheetDocument.Open(ms, true))
        {
            var wbPart = doc.WorkbookPart ?? throw new InvalidOperationException("WorkbookPart no encontrado.");
            var hoja = wbPart.Workbook.Descendants<Sheet>()
                .FirstOrDefault(s => string.Equals(s.Name?.Value, hojaReporteNombre, StringComparison.OrdinalIgnoreCase))
                ?? wbPart.Workbook.Descendants<Sheet>().First();
            var wsPart = (WorksheetPart)wbPart.GetPartById(hoja.Id!);

            LimpiarPanes(wsPart);

            var drawingsPart = wsPart.DrawingsPart ?? wsPart.AddNewPart<DrawingsPart>();
            if (drawingsPart.WorksheetDrawing == null)
                drawingsPart.WorksheetDrawing = new Xdr.WorksheetDrawing();

            InsertarDrawing(wsPart, drawingsPart);

            uint chartIndex = (uint)drawingsPart.ChartParts.Count() + 1;
            foreach (var spec in charts)
            {
                var chartPart = drawingsPart.AddNewPart<ChartPart>();
                chartPart.ChartSpace = ConstruirChartSpace(spec);
                chartPart.ChartSpace.Save();

                string relId = drawingsPart.GetIdOfPart(chartPart);
                drawingsPart.WorksheetDrawing.Append(CrearTwoCellAnchor(spec, relId, chartIndex));
                chartIndex++;
            }

            drawingsPart.WorksheetDrawing.Save();
            wsPart.Worksheet.Save();

            // Asegurar que los gráficos pueden leer datos de hojas ocultas.
            foreach (var cp in drawingsPart.ChartParts)
            {
                var plotVisOnly = cp.ChartSpace.Descendants<C.PlotVisibleOnly>().FirstOrDefault();
                if (plotVisOnly != null) plotVisOnly.Val = false;
                cp.ChartSpace.Save();
            }

            wbPart.Workbook.Save();
        }

        return ms.ToArray();
    }

    public static void LimpiarPanes(WorksheetPart wsPart)
    {
        var sheetViews = wsPart.Worksheet.GetFirstChild<SheetViews>();
        if (sheetViews == null) return;
        foreach (var sv in sheetViews.Elements<SheetView>())
        {
            sv.RemoveAllChildren<Pane>();
            var sels = sv.Elements<Selection>().ToList();
            foreach (var sel in sels) sel.Remove();
            sv.Append(new Selection { ActiveCell = "B3", SequenceOfReferences = new ListValue<StringValue> { InnerText = "B3" } });
        }
    }

    private static void InsertarDrawing(WorksheetPart wsPart, DrawingsPart drawingsPart)
    {
        var drawing = wsPart.Worksheet.Elements<Drawing>().FirstOrDefault();
        string relId = wsPart.GetIdOfPart(drawingsPart);
        if (drawing == null)
        {
            drawing = new Drawing { Id = relId };
            // Orden SpreadsheetML: drawing va antes de legacyDrawing/controls/oleObjects/tableParts/extLst
            OpenXmlElement? before = wsPart.Worksheet.Elements<LegacyDrawing>().FirstOrDefault() as OpenXmlElement
                ?? wsPart.Worksheet.Elements<OleObjects>().FirstOrDefault() as OpenXmlElement
                ?? wsPart.Worksheet.Elements<Controls>().FirstOrDefault() as OpenXmlElement
                ?? wsPart.Worksheet.Elements<TableParts>().FirstOrDefault() as OpenXmlElement
                ?? wsPart.Worksheet.Elements<ExtensionList>().FirstOrDefault() as OpenXmlElement;
            if (before != null) wsPart.Worksheet.InsertBefore(drawing, before);
            else wsPart.Worksheet.Append(drawing);
        }
        else
        {
            drawing.Id = relId;
        }
    }

    private static Xdr.TwoCellAnchor CrearTwoCellAnchor(ChartSpec spec, string relId, uint chartIndex)
    {
        var anchor = new Xdr.TwoCellAnchor();
        anchor.Append(new Xdr.FromMarker(
            new Xdr.ColumnId(spec.FromCol.ToString()),
            new Xdr.ColumnOffset(spec.FromColOffset.ToString()),
            new Xdr.RowId(spec.FromRow.ToString()),
            new Xdr.RowOffset(spec.FromRowOffset.ToString())));
        anchor.Append(new Xdr.ToMarker(
            new Xdr.ColumnId(spec.ToCol.ToString()),
            new Xdr.ColumnOffset(spec.ToColOffset.ToString()),
            new Xdr.RowId(spec.ToRow.ToString()),
            new Xdr.RowOffset(spec.ToRowOffset.ToString())));

        var graphicFrame = new Xdr.GraphicFrame(
            new Xdr.NonVisualGraphicFrameProperties(
                new Xdr.NonVisualDrawingProperties { Id = chartIndex + 1000u, Name = $"Chart_{chartIndex}" },
                new Xdr.NonVisualGraphicFrameDrawingProperties(new A.GraphicFrameLocks { NoChangeAspect = true })),
            new Xdr.Transform(
                new A.Offset { X = 0, Y = 0 },
                new A.Extents { Cx = 0, Cy = 0 }),
            new A.Graphic(new A.GraphicData(
                new C.ChartReference { Id = relId })
            { Uri = "http://schemas.openxmlformats.org/drawingml/2006/chart" }));

        anchor.Append(graphicFrame);
        anchor.Append(new Xdr.ClientData());
        return anchor;
    }

    private static C.ChartSpace ConstruirChartSpace(ChartSpec spec)
    {
        C.Chart chart = spec.Kind == ChartKind.Doughnut
            ? ConstruirDoughnutChart(spec)
            : ConstruirBarChart(spec);

        var chartSpace = new C.ChartSpace();
        chartSpace.AddNamespaceDeclaration("c", "http://schemas.openxmlformats.org/drawingml/2006/chart");
        chartSpace.AddNamespaceDeclaration("a", "http://schemas.openxmlformats.org/drawingml/2006/main");
        chartSpace.AddNamespaceDeclaration("r", "http://schemas.openxmlformats.org/officeDocument/2006/relationships");
        chartSpace.Append(new C.Date1904 { Val = false });
        chartSpace.Append(new C.EditingLanguage { Val = "es-ES" });
        chartSpace.Append(new C.RoundedCorners { Val = false });
        chartSpace.Append(chart);
        chartSpace.Append(new C.ShapeProperties(
            new A.NoFill(),
            new A.Outline(new A.NoFill()),
            new A.EffectList()));
        return chartSpace;
    }

    private static C.Chart ConstruirDoughnutChart(ChartSpec spec)
    {
        var series = spec.Series[0];
        var doughnut = new C.DoughnutChart();
        doughnut.Append(new C.VaryColors { Val = true });
        doughnut.Append(CrearPieSeries(series, 0u, spec));
        doughnut.Append(new C.DataLabels(
            CrearDefaultTextProps(9, "242424"),
            new C.ShowLegendKey { Val = false },
            new C.ShowValue { Val = spec.ShowValueLabels && !spec.ShowPercentLabels },
            new C.ShowCategoryName { Val = spec.ShowCategoryNameInLabels },
            new C.ShowSeriesName { Val = false },
            new C.ShowPercent { Val = spec.ShowPercentLabels },
            new C.ShowBubbleSize { Val = false },
            new C.ShowLeaderLines { Val = false }));
        doughnut.Append(new C.FirstSliceAngle { Val = 0 });
        doughnut.Append(new C.HoleSize { Val = 60 });

        var plotArea = new C.PlotArea();
        plotArea.Append(new C.Layout());
        plotArea.Append(doughnut);

        var chart = new C.Chart();
        chart.Append(new C.Title(
            new C.ChartText(CrearRichText(spec.Title, 12, "92702F", true)),
            new C.Overlay { Val = false }));
        chart.Append(new C.AutoTitleDeleted { Val = false });
        chart.Append(plotArea);
        chart.Append(new C.Legend(
            new C.LegendPosition { Val = C.LegendPositionValues.Bottom },
            new C.Overlay { Val = false },
            CrearDefaultTextProps(9, "242424")));
        chart.Append(new C.PlotVisibleOnly { Val = false });
        chart.Append(new C.DisplayBlanksAs { Val = C.DisplayBlanksAsValues.Gap });
        chart.Append(new C.ShowDataLabelsOverMaximum { Val = false });
        return chart;
    }

    private static C.Chart ConstruirBarChart(ChartSpec spec)
    {
        var barChart = new C.BarChart();
        barChart.Append(new C.BarDirection { Val = C.BarDirectionValues.Bar });
        barChart.Append(new C.BarGrouping { Val = C.BarGroupingValues.Clustered });
        barChart.Append(new C.VaryColors { Val = false });

        uint idx = 0;
        foreach (var s in spec.Series)
            barChart.Append(CrearBarSeries(s, idx++, spec));

        barChart.Append(new C.DataLabels(
            CrearDefaultTextProps(9, "242424"),
            new C.ShowLegendKey { Val = false },
            new C.ShowValue { Val = spec.ShowValueLabels },
            new C.ShowCategoryName { Val = false },
            new C.ShowSeriesName { Val = false },
            new C.ShowPercent { Val = false },
            new C.ShowBubbleSize { Val = false }));
        barChart.Append(new C.GapWidth { Val = 80 });
        barChart.Append(new C.AxisId { Val = 48650112u });
        barChart.Append(new C.AxisId { Val = 48672768u });

        var plotArea = new C.PlotArea();
        plotArea.Append(new C.Layout());
        plotArea.Append(barChart);

        var catAxis = new C.CategoryAxis();
        catAxis.Append(new C.AxisId { Val = 48650112u });
        catAxis.Append(new C.Scaling(new C.Orientation { Val = C.OrientationValues.MinMax }));
        catAxis.Append(new C.Delete { Val = false });
        catAxis.Append(new C.AxisPosition { Val = C.AxisPositionValues.Left });
        catAxis.Append(new C.NumberingFormat { FormatCode = "General", SourceLinked = true });
        catAxis.Append(new C.MajorTickMark { Val = C.TickMarkValues.None });
        catAxis.Append(new C.MinorTickMark { Val = C.TickMarkValues.None });
        catAxis.Append(new C.TickLabelPosition { Val = C.TickLabelPositionValues.NextTo });
        catAxis.Append(CrearAxisShapeProps());
        catAxis.Append(CrearDefaultTextProps(9, "242424"));
        catAxis.Append(new C.CrossingAxis { Val = 48672768u });
        catAxis.Append(new C.Crosses { Val = C.CrossesValues.AutoZero });
        catAxis.Append(new C.AutoLabeled { Val = true });
        catAxis.Append(new C.LabelAlignment { Val = C.LabelAlignmentValues.Center });
        catAxis.Append(new C.LabelOffset { Val = (UInt16Value)100U });
        catAxis.Append(new C.NoMultiLevelLabels { Val = false });

        var valAxis = new C.ValueAxis();
        valAxis.Append(new C.AxisId { Val = 48672768u });
        valAxis.Append(new C.Scaling(
            new C.Orientation { Val = C.OrientationValues.MinMax },
            new C.MinAxisValue { Val = 0 }));
        valAxis.Append(new C.Delete { Val = false });
        valAxis.Append(new C.AxisPosition { Val = C.AxisPositionValues.Bottom });
        valAxis.Append(new C.MajorGridlines(CrearGridlineShapeProps()));
        valAxis.Append(new C.NumberingFormat
        {
            FormatCode = spec.ValueNumberFormat ?? (spec.CurrencyValues ? "\"Bs\" #,##0.00" : "0"),
            SourceLinked = false
        });
        valAxis.Append(new C.MajorTickMark { Val = C.TickMarkValues.None });
        valAxis.Append(new C.MinorTickMark { Val = C.TickMarkValues.None });
        valAxis.Append(new C.TickLabelPosition { Val = C.TickLabelPositionValues.NextTo });
        valAxis.Append(CrearAxisShapeProps());
        valAxis.Append(CrearDefaultTextProps(8, "786340"));
        valAxis.Append(new C.CrossingAxis { Val = 48650112u });
        valAxis.Append(new C.Crosses { Val = C.CrossesValues.AutoZero });
        valAxis.Append(new C.CrossBetween { Val = C.CrossBetweenValues.Between });

        plotArea.Append(catAxis);
        plotArea.Append(valAxis);

        var chart = new C.Chart();
        chart.Append(new C.Title(
            new C.ChartText(CrearRichText(spec.Title, 12, "92702F", true)),
            new C.Overlay { Val = false }));
        chart.Append(new C.AutoTitleDeleted { Val = false });
        chart.Append(plotArea);
        // Sin leyenda para barras de una sola serie (el título ya describe el indicador)
        chart.Append(new C.PlotVisibleOnly { Val = false });
        chart.Append(new C.DisplayBlanksAs { Val = C.DisplayBlanksAsValues.Gap });
        chart.Append(new C.ShowDataLabelsOverMaximum { Val = false });
        return chart;
    }

    private static C.PieChartSeries CrearPieSeries(ChartSeries series, uint index, ChartSpec spec)
    {
        var s = new C.PieChartSeries();
        s.Append(new C.Index { Val = index });
        s.Append(new C.Order { Val = index });
        s.Append(new C.SeriesText(new C.NumericValue(series.Name)));

        if (series.PointColors != null)
        {
            for (uint i = 0; i < series.PointColors.Length; i++)
            {
                var dpt = new C.DataPoint();
                dpt.Append(new C.Index { Val = i });
                dpt.Append(new C.Bubble3D { Val = false });
                dpt.Append(new C.ChartShapeProperties(
                    new A.SolidFill(new A.RgbColorModelHex { Val = ColorHex(series.PointColors[i]) }),
                    new A.Outline(new A.SolidFill(new A.RgbColorModelHex { Val = "FFFFFF" })) { Width = 12700 }));
                s.Append(dpt);
            }
        }

        s.Append(CrearCategoryAxisData(series.CategoriesRange));
        s.Append(CrearValues(series.ValuesRange, spec.ValueNumberFormat ?? (spec.CurrencyValues ? "\"Bs\" #,##0.00" : "0")));
        return s;
    }

    private static C.BarChartSeries CrearBarSeries(ChartSeries series, uint index, ChartSpec spec)
    {
        var s = new C.BarChartSeries();
        s.Append(new C.Index { Val = index });
        s.Append(new C.Order { Val = index });
        s.Append(new C.SeriesText(new C.NumericValue(series.Name)));

        var color = spec.SeriesRgb ?? "B45309";
        s.Append(new C.ChartShapeProperties(
            new A.SolidFill(new A.RgbColorModelHex { Val = color }),
            new A.Outline(new A.NoFill())));
        s.Append(new C.InvertIfNegative { Val = false });
        s.Append(CrearCategoryAxisData(series.CategoriesRange));
        s.Append(CrearValues(series.ValuesRange, spec.ValueNumberFormat ?? (spec.CurrencyValues ? "\"Bs\" #,##0.00" : "0")));
        return s;
    }

    private static C.CategoryAxisData CrearCategoryAxisData(string range)
    {
        return new C.CategoryAxisData(new C.StringReference(
            new C.Formula(range),
            new C.StringCache(new C.PointCount { Val = 0 })));
    }

    private static C.Values CrearValues(string range, string formatCode)
    {
        return new C.Values(new C.NumberReference(
            new C.Formula(range),
            new C.NumberingCache(
                new C.FormatCode(formatCode),
                new C.PointCount { Val = 0 })));
    }

    private static C.RichText CrearRichText(string text, double sizePt, string rgb, bool bold)
    {
        var props = new A.RunProperties(
            new A.SolidFill(new A.RgbColorModelHex { Val = rgb }),
            new A.LatinFont { Typeface = "Calibri" },
            new A.EastAsianFont { Typeface = "Calibri" },
            new A.ComplexScriptFont { Typeface = "Calibri" })
        {
            FontSize = (int)(sizePt * 100),
            Bold = bold
        };

        return new C.RichText(
            new A.BodyProperties(),
            new A.ListStyle(),
            new A.Paragraph(
                new A.ParagraphProperties(new A.DefaultRunProperties()),
                new A.Run(props, new A.Text(text))));
    }

    private static C.TextProperties CrearDefaultTextProps(double sizePt, string rgb)
    {
        return new C.TextProperties(
            new A.BodyProperties(),
            new A.ListStyle(),
            new A.Paragraph(
                new A.ParagraphProperties(
                    new A.DefaultRunProperties(
                        new A.SolidFill(new A.RgbColorModelHex { Val = rgb }),
                        new A.LatinFont { Typeface = "Calibri" },
                        new A.EastAsianFont { Typeface = "Calibri" },
                        new A.ComplexScriptFont { Typeface = "Calibri" })
                    { FontSize = (int)(sizePt * 100) })));
    }

    private static C.ShapeProperties CrearAxisShapeProps()
    {
        return new C.ShapeProperties(
            new A.NoFill(),
            new A.Outline(new A.SolidFill(new A.RgbColorModelHex { Val = "D1D1D1" })) { Width = 9525 },
            new A.EffectList());
    }

    private static C.ShapeProperties CrearGridlineShapeProps()
    {
        return new C.ShapeProperties(
            new A.Outline(new A.SolidFill(new A.RgbColorModelHex { Val = "D1D1D1" })) { Width = 9525 });
    }

    private static string ColorHex(uint argbOrRgb) => (argbOrRgb & 0xFFFFFF).ToString("X6");
}
