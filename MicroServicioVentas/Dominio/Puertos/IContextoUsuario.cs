namespace MicroServicioVentas.Dominio.Puertos;

/// <summary>Identidad del empleado autenticado, resuelta desde el JWT.</summary>
public interface IContextoUsuario
{
    int? IdEmpleadoActual { get; }

    string NombreUsuarioActual { get; }
}
