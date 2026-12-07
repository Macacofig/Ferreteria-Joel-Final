using ClosedXML.Excel;
using MicroServicioReportes.Aplicacion.Modelos;
using MicroServicioReportes.Aplicacion.Puertos;
using MicroServicioReportes.Aplicacion.Servicios;
using MicroServicioReportes.Infraestructura.Implementaciones;
using Xunit;

namespace MicroServicioReportes.Tests;

public sealed class ReportesTests
{
    private sealed class Fuentes : IFuenteInventario, IFuenteVentas
    {
        public int Llamadas { get; private set; }
        public Task<IReadOnlyList<ProductoInventario>> ObtenerAsync(string token, CancellationToken ct)
        {
            Llamadas++;
            Assert.Equal("token", token);
            return Task.FromResult<IReadOnlyList<ProductoInventario>>([
                new("P1", "Incluido", null, "Marca", "Categoría", 500, 10, true),
                new("P2", "Sin stock", "", "", "", 100, 9, true),
                new("P3", "Caro", "", "", "", 501, 10, true),
                new("P4", "Inactivo", "", "", "", 100, 50, false)]);
        }

        public Task<IReadOnlyList<VentaProducto>> ObtenerAsync(
            int cantidadMinima, string metodoPago, string token, CancellationToken ct)
        {
            Llamadas++;
            Assert.Equal(3, cantidadMinima);
            Assert.Equal("Efectivo", metodoPago);
            return Task.FromResult<IReadOnlyList<VentaProducto>>([
                new("P1", "Primero", 4, 75), new("P2", "Segundo", 5, 25)]);
        }
    }

    [Fact]
    public async Task InventarioFiltraLimitesEInactivos()
    {
        var fuente = new Fuentes();
        var servicio = new ReportesConsultaService(fuente, fuente);
        var r = await servicio.InventarioAsync(10, 500, "jrios", "Joel", "token", default);
        Assert.Equal("P1", Assert.Single(r.Lineas).Codigo);
        Assert.Equal(10, r.TotalStock);
        Assert.Equal(500, r.PrecioPromedio);
        Assert.InRange((DateTime.UtcNow.AddHours(-4) - r.GeneradoEl).TotalSeconds, -2, 2);
    }

    [Fact]
    public async Task EstadisticasCalculaTotalesYParticipacion()
    {
        var fuente = new Fuentes();
        var r = await new ReportesConsultaService(fuente, fuente)
            .EstadisticasAsync(3, " efectivo ", "jrios", "Joel", "token", default);
        Assert.Equal(9, r.TotalUnidades);
        Assert.Equal(100, r.TotalImporte);
        Assert.Equal(75, r.Filas[0].Participacion);
        Assert.Equal(100, r.Filas.Sum(f => f.Participacion));
    }

    [Fact]
    public async Task FiltrosInvalidosNoConsultanDependencias()
    {
        var fuente = new Fuentes();
        var servicio = new ReportesConsultaService(fuente, fuente);
        await Assert.ThrowsAsync<ArgumentException>(() => servicio.InventarioAsync(-1, 500, "", "", "", default));
        await Assert.ThrowsAsync<ArgumentException>(() => servicio.InventarioAsync(0, 0, "", "", "", default));
        await Assert.ThrowsAsync<ArgumentException>(() => servicio.EstadisticasAsync(0, "Otro", "", "", "", default));
        Assert.Equal(0, fuente.Llamadas);
    }

    [Fact]
    public async Task SinDatosDevuelveCerosYExportacionesValidas()
    {
        var fuente = new Fuentes();
        var r = await new ReportesConsultaService(fuente, fuente)
            .InventarioAsync(1000, 500, "jrios", "Joel", "token", default);
        Assert.Empty(r.Lineas);
        Assert.Equal(0, r.PrecioPromedio);
        var tabla = TablasReportes.Crear(r);
        var exportador = new ExportadorReportes();
        Assert.StartsWith("%PDF-", System.Text.Encoding.ASCII.GetString(exportador.Pdf(tabla), 0, 5));
        using var libro = new XLWorkbook(new MemoryStream(exportador.Excel(tabla)));
        Assert.Equal("Stock", libro.Worksheet(1).Cell(6, 7).GetString());
    }

    [Fact]
    public void ExcelConservaNumerosYNoEjecutaFormulas()
    {
        var tabla = new TablaReporte("Prueba", "", "Joel", DateTime.Now, "",
            ["Texto", "Importe"], [new object[] { "=1+1", 12.5m }]);
        using var libro = new XLWorkbook(new MemoryStream(new ExportadorReportes().Excel(tabla)));
        var hoja = libro.Worksheet(1);
        Assert.False(hoja.Cell(7, 1).HasFormula);
        Assert.Equal("=1+1", hoja.Cell(7, 1).GetString());
        Assert.Equal(12.5, hoja.Cell(7, 2).GetDouble());
    }
}
