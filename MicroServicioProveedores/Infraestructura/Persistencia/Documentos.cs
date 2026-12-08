using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace MicroServicioProveedores.Infraestructura.Persistencia;

internal class ProveedorDocumento
{
    [BsonId]
    public int Id { get; set; }

    [BsonElement("razonSocial")]
    public string RazonSocial { get; set; } = string.Empty;

    [BsonElement("nit")]
    public string Nit { get; set; } = string.Empty;

    [BsonElement("contacto")]
    public string Contacto { get; set; } = string.Empty;

    [BsonElement("telefono")]
    public string Telefono { get; set; } = string.Empty;

    [BsonElement("nombreResponsable")]
    public string NombreResponsable { get; set; } = string.Empty;

    [BsonElement("estado")]
    public bool Estado { get; set; } = true;

    [BsonElement("fechaCreacion")]
    [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
    public DateTime FechaCreacion { get; set; }

    [BsonElement("usuarioCreacion")]
    public int? UsuarioCreacion { get; set; }

    [BsonElement("fechaModificacion")]
    [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
    public DateTime? FechaModificacion { get; set; }

    [BsonElement("usuarioModificacion")]
    public int? UsuarioModificacion { get; set; }

    [BsonElement("fechaBaja")]
    [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
    public DateTime? FechaBaja { get; set; }

    [BsonElement("usuarioBaja")]
    public int? UsuarioBaja { get; set; }
}

internal class ContadorDocumento
{
    [BsonId]
    public string Id { get; set; } = string.Empty;

    [BsonElement("secuencia")]
    public int Secuencia { get; set; }
}
