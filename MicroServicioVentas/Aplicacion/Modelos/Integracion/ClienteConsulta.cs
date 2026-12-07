using MicroServicioVentas.Dominio.Resultados;

namespace MicroServicioVentas.Aplicacion.Modelos;

/// <summary>Cliente resuelto desde MicroServicioClientes.</summary>
public sealed class ClienteConsulta
{
    public int IdCliente { get; set; }

    public int? Ci { get; set; }

    public string? Extension { get; set; }

    public string Nombre { get; set; } = string.Empty;

    public string Apellido { get; set; } = string.Empty;

    public bool Activo { get; set; } = true;

    public string NombreCompleto =>
        string.Join(' ', new[] { Nombre, Apellido }
            .Where(t => !string.IsNullOrWhiteSpace(t)));

    public string CiCompleta =>
        Ci is null
            ? string.Empty
            : Extension is null
                ? Ci.Value.ToString()
                : $"{Ci.Value}-{Extension}";
}
