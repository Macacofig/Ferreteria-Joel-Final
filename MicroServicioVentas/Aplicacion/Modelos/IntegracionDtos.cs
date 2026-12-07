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

/// <summary>Datos mínimos para crear un cliente desde el flujo de venta.</summary>
public sealed class DatosClienteNuevo
{
    public int? Ci { get; set; }

    public string? Extension { get; set; }

    public string Nombre { get; set; } = string.Empty;

    public string Apellido { get; set; } = string.Empty;
}

/// <summary>Producto resuelto desde MicroServicioProductos.</summary>
public sealed class ProductoConsulta
{
    public int IdProducto { get; set; }

    public string Codigo { get; set; } = string.Empty;

    public string Nombre { get; set; } = string.Empty;

    public string? Descripcion { get; set; }

    public string? Marca { get; set; }

    public string? Categoria { get; set; }

    public string UnidadMedida { get; set; } = string.Empty;

    public decimal PrecioVenta { get; set; }

    public int CantidadStock { get; set; }

    public byte Estado { get; set; } = 1;
}

/// <summary>Mensaje de arranque de una saga de venta/anulación.</summary>
public sealed class MensajeSagaVenta
{
    public Guid IdEvento { get; set; } = Guid.NewGuid();

    public string CorrelationId { get; set; } = string.Empty;

    public int IdVenta { get; set; }

    public string Tipo { get; set; } = string.Empty;
}

/// <summary>Respuesta genérica de los gateways HTTP hacia otros servicios.</summary>
public sealed class ResultadoIntegracion<T>
{
    public bool Exito { get; set; }

    public string Mensaje { get; set; } = string.Empty;

    public T? Dato { get; set; }

    public TipoError TipoError { get; set; } = TipoError.Comunicacion;
}

/// <summary>
/// Forma JSON que publica MicroServicioProductos en buscar/catálogo/{id}.
/// Ventas la traduce a su propio modelo de integración.
/// </summary>
public sealed class ProductoApiIntegracion
{
    public int IdProducto { get; set; }

    public string Codigo { get; set; } = string.Empty;

    public string Nombre { get; set; } = string.Empty;

    public string? Descripcion { get; set; }

    public string? MarcaNombre { get; set; }

    public string? CategoriaNombre { get; set; }

    public string UnidadMedida { get; set; } = string.Empty;

    public decimal PrecioVenta { get; set; }

    public int CantidadStock { get; set; }

    public byte Estado { get; set; }
}
