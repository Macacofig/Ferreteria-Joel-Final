using System.Security.Claims;
using MicroServicioProveedores.Aplicacion.Puertos;

namespace MicroServicioProveedores.Infraestructura.Seguridad;

/// <summary>
/// Adaptador de <see cref="IContextoUsuario"/>: toma el identificador del
/// empleado desde el claim <c>id_empleado</c> del JWT validado. Es el mismo
/// criterio que usan los microservicios de usuarios, productos y clientes.
/// </summary>
public sealed class ContextoUsuarioHttp : IContextoUsuario
{
    private readonly IHttpContextAccessor _accesor;

    public ContextoUsuarioHttp(IHttpContextAccessor accesor)
    {
        _accesor = accesor;
    }

    public int? IdEmpleadoActual =>
        int.TryParse(
            _accesor.HttpContext?.User?.FindFirstValue("id_empleado"),
            out int id)
            ? id
            : null;
}
