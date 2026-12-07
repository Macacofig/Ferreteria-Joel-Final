namespace MicroServicioReportes.Aplicacion.Puertos;

using MicroServicioReportes.Dominio.Entidades;

public interface IFacturaPdfGenerator
{
    /// <summary>Genera el contenido PDF para una factura.</summary>
    byte[] Generar(Factura factura);
}
