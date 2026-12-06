namespace MicroServicioProveedores.Dominio.Puertos;

/// <summary>
/// Contrato del creador del Método de Fábrica. Vive en Dominio para que
/// Aplicación y Dominio puedan pedir repositorios sin depender de
/// Infraestructura (regla de dependencias de Clean Architecture).
/// </summary>
/// <typeparam name="TRepositorio">Contrato de repositorio solicitado.</typeparam>
public interface ICreadorRepositorio<TRepositorio>
{
    TRepositorio CrearRepositorio();
}
