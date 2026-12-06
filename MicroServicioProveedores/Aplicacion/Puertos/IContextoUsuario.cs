namespace MicroServicioProveedores.Aplicacion.Puertos;

/// <summary>
/// Puerto de salida: quién ejecuta la operación. La auditoría guarda el
/// identificador numérico del empleado autenticado, no su nombre de usuario.
/// </summary>
public interface IContextoUsuario
{
    int? IdEmpleadoActual { get; }
}
