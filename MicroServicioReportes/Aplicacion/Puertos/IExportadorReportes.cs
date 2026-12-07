using MicroServicioReportes.Aplicacion.Modelos;

namespace MicroServicioReportes.Aplicacion.Puertos;

public sealed record TablaReporte(
    string Titulo, string Criterios, string Usuario, DateTime Fecha,
    string Resumen, string[] Columnas, IReadOnlyList<object[]> Filas);

public interface IExportadorReportes
{
    byte[] Pdf(TablaReporte tabla);
    byte[] Excel(TablaReporte tabla);
}
