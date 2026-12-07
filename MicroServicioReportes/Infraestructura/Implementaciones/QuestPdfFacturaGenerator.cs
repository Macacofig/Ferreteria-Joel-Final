using MicroServicioReportes.Aplicacion.Puertos;
using MicroServicioReportes.Dominio.Entidades;
using MicroServicioReportes.Dominio.Utilidades;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace MicroServicioReportes.Infraestructura.Implementaciones;

/// <summary>
/// Generador del comprobante de venta en PDF (QuestPDF). Reproduce la línea
/// gráfica del proyecto: logo "FJ" amarillo, datos generales, detalle de
/// productos, totales y pie con fecha/hora de generación y paginación.
/// </summary>
public sealed class QuestPdfFacturaGenerator : IFacturaPdfGenerator
{
    private const string ColorMarca = "#FFC824";
    private const string ColorMarcaTexto = "#A16207";
    private const string ColorBorde = "#D1D5DB";
    private const string ColorTextoSecundario = "#6B7280";
    private const string ColorTexto = "#1D1D1F";

    static QuestPdfFacturaGenerator()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] Generar(Factura factura)
    {
        return Document.Create(documento =>
        {
            documento.Page(pagina =>
            {
                pagina.Size(PageSizes.A4);
                pagina.Margin(36);
                pagina.DefaultTextStyle(x => x.FontSize(10).FontColor(ColorTexto));

                pagina.Header().Element(c => ComponerCabecera(c, factura));
                pagina.Content().Element(c => ComponerContenido(c, factura));
                pagina.Footer().Element(c => ComponerPie(c, factura));
            });
        }).GeneratePdf();
    }

    private static void ComponerCabecera(IContainer contenedor, Factura factura)
    {
        contenedor.PaddingBottom(10).BorderBottom(1).BorderColor(ColorBorde).Row(fila =>
        {
            fila.RelativeItem().Row(marca =>
            {
                marca.AutoItem().Width(45).Height(45)
                    .Background(ColorMarca).AlignCenter().AlignMiddle()
                    .Text("FJ").Bold().FontSize(22).FontColor(ColorTexto);

                marca.RelativeItem().PaddingLeft(10).Column(col =>
                {
                    col.Item().Text(texto =>
                    {
                        texto.Span("FERRETERÍA ").Bold().FontSize(18);
                        texto.Span("JOEL").Bold().FontSize(18).FontColor(ColorMarcaTexto);
                    });
                    col.Item().Text("Herramientas y materiales de construcción")
                        .FontSize(9).FontColor(ColorTextoSecundario);
                    col.Item().Text("Av. Central N.º 123, El Alto · La Paz · +591 2 123 4567")
                        .FontSize(8).FontColor(ColorTextoSecundario);
                });
            });

            fila.ConstantItem(190).AlignRight().Column(col =>
            {
                col.Item().AlignRight().Text("COMPROBANTE DE VENTA")
                    .Bold().FontSize(12);
                col.Item().AlignRight().Text(factura.CodigoVenta)
                    .FontSize(9).FontColor(ColorTextoSecundario);
                col.Item().AlignRight()
                    .Text($"Emitido: {factura.FechaGeneracion:dd/MM/yyyy HH:mm}")
                    .FontSize(8).FontColor(ColorTextoSecundario);
            });
        });
    }

    private static void ComponerContenido(IContainer contenedor, Factura factura)
    {
        contenedor.PaddingTop(14).Column(col =>
        {
            col.Spacing(12);

            col.Item().Element(c => ComponerDatosGenerales(c, factura));
            col.Item().Element(c => ComponerDetalle(c, factura));
            col.Item().Element(c => ComponerTotales(c, factura));

            col.Item().Text(texto =>
            {
                texto.Span("Son: ").Bold();
                texto.Span(NumeroALetras.EnLetras(factura.Total));
            });
        });
    }

    private static void ComponerDatosGenerales(IContainer contenedor, Factura factura)
    {
        contenedor.Table(tabla =>
        {
            tabla.ColumnsDefinition(c =>
            {
                c.RelativeColumn();
                c.RelativeColumn();
                c.RelativeColumn();
            });

            Dato(tabla, "Cliente", factura.NombreCliente);
            Dato(tabla, "CI", factura.CiCliente);
            Dato(tabla, "Método de pago", factura.MetodoPago);
            Dato(tabla, "Estado del pago", factura.EstadoPago);
            Dato(tabla, "Generado por", NombreAbreviado.De(factura.UsuarioGeneracion));
            Dato(tabla, "Fecha de emisión", factura.FechaGeneracion.ToString("dd/MM/yyyy HH:mm"));
        });
    }

    private static void Dato(TableDescriptor tabla, string etiqueta, string valor)
    {
        tabla.Cell().PaddingBottom(6).Column(col =>
        {
            col.Item().Text(etiqueta).FontSize(8).FontColor(ColorTextoSecundario);
            col.Item().Text(string.IsNullOrWhiteSpace(valor) ? "—" : valor).SemiBold();
        });
    }

    private static void ComponerDetalle(IContainer contenedor, Factura factura)
    {
        contenedor.Table(tabla =>
        {
            tabla.ColumnsDefinition(c =>
            {
                c.RelativeColumn(5);
                c.RelativeColumn(1.6f);
                c.RelativeColumn(2);
                c.RelativeColumn(2);
            });

            tabla.Header(cabecera =>
            {
                cabecera.Cell().Element(EstiloCabecera).Text("Producto").Bold();
                cabecera.Cell().Element(EstiloCabecera).Text("Und.").Bold();
                cabecera.Cell().Element(EstiloCabecera).AlignRight().Text("Precio").Bold();
                cabecera.Cell().Element(EstiloCabecera).AlignRight().Text("Importe").Bold();
            });

            foreach (LineaFactura linea in factura.Lineas)
            {
                tabla.Cell().Element(EstiloCelda).Column(col =>
                {
                    col.Item().Text(linea.NombreProducto).SemiBold();
                    col.Item().Text(linea.CodigoProducto)
                        .FontSize(8).FontColor(ColorTextoSecundario);
                });
                tabla.Cell().Element(EstiloCelda).Text($"{linea.Cantidad} {linea.Unidad}");
                tabla.Cell().Element(EstiloCelda).AlignRight()
                    .Text($"{linea.PrecioUnitario:N2} Bs");
                tabla.Cell().Element(EstiloCelda).AlignRight()
                    .Text($"{linea.Total:N2} Bs");
            }
        });
    }

    private static void ComponerTotales(IContainer contenedor, Factura factura)
    {
        contenedor.AlignRight().Width(250).Column(col =>
        {
            if (factura.Descuento > 0)
            {
                col.Item().Row(fila =>
                {
                    fila.RelativeItem().Text("Subtotal")
                        .FontSize(9).FontColor(ColorTextoSecundario);
                    fila.AutoItem().Text($"{factura.Subtotal:N2} Bs").FontSize(9);
                });

                string detalle = string.IsNullOrWhiteSpace(factura.DescuentoDetalle)
                    ? "Descuento"
                    : $"Descuento ({factura.DescuentoDetalle})";

                col.Item().Row(fila =>
                {
                    fila.RelativeItem().Text(detalle)
                        .FontSize(9).FontColor(ColorTextoSecundario);
                    fila.AutoItem().Text($"-{factura.Descuento:N2} Bs")
                        .FontSize(9).FontColor(ColorMarcaTexto);
                });
            }

            col.Item().PaddingTop(4).BorderTop(1).BorderColor(ColorBorde).Row(fila =>
            {
                fila.RelativeItem().Text("TOTAL").Bold().FontSize(12);
                fila.AutoItem().Text($"{factura.Total:N2} Bs").Bold().FontSize(12);
            });
        });
    }

    private static void ComponerPie(IContainer contenedor, Factura factura)
    {
        contenedor.BorderTop(1).BorderColor(ColorBorde).PaddingTop(6).Row(fila =>
        {
            fila.RelativeItem()
                .Text($"Generado el {factura.FechaGeneracion:dd/MM/yyyy HH:mm:ss} · {NombreAbreviado.De(factura.UsuarioGeneracion)}")
                .FontSize(8).FontColor(ColorTextoSecundario);

            fila.AutoItem().Text(texto =>
            {
                texto.DefaultTextStyle(x => x.FontSize(8).FontColor(ColorTextoSecundario));
                texto.Span("Página ");
                texto.CurrentPageNumber();
                texto.Span(" de ");
                texto.TotalPages();
            });
        });
    }

    private static IContainer EstiloCabecera(IContainer c) =>
        c.Background(ColorMarca).PaddingVertical(5).PaddingHorizontal(6);

    private static IContainer EstiloCelda(IContainer c) =>
        c.BorderBottom(1).BorderColor(ColorBorde).PaddingVertical(5).PaddingHorizontal(6);
}
