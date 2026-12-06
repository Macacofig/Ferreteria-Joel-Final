namespace MicroServicioClientes.Dominio.Entidades;

/// <summary>Cliente de la ferretería (tabla <c>cliente</c>).</summary>
public sealed class Cliente
{
    public int IdCliente { get; set; }

    /// <summary>Cédula de identidad numérica. Es opcional, pero única cuando se registra.</summary>
    public int? Ci { get; set; }

    /// <summary>Extensión de la CI (por ejemplo, LP, CB, SC). Es opcional.</summary>
    public string? Extension { get; set; }

    public string Nombre { get; set; } = string.Empty;

    public string Apellido { get; set; } = string.Empty;

    public string? Correo { get; set; }

    public string? Telefono { get; set; }

    public string? Direccion { get; set; }

    /// <summary>La baja es lógica: nunca se borra la fila.</summary>
    public bool Activo { get; set; } = true;

    public DateTime FechaCreacion { get; set; }

    /// <summary>Identificador del empleado que creó el registro.</summary>
    public int? UsuarioCreacion { get; set; }

    public DateTime? FechaModificacion { get; set; }

    /// <summary>Identificador del empleado que modificó el registro.</summary>
    public int? UsuarioModificacion { get; set; }

    /// <summary>Fecha de la baja lógica; <c>null</c> mientras está activo.</summary>
    public DateTime? FechaBaja { get; set; }

    /// <summary>Identificador del empleado que realizó la baja lógica.</summary>
    public int? UsuarioBaja { get; set; }
}
