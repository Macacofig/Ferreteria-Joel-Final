using MongoDB.Bson;
using MongoDB.Driver;
using MicroServicioProveedores.Comun;

namespace MicroServicioProveedores.Infraestructura.Persistencia;

public class MongoInicializadorProveedores
{
    private const string ColeccionProveedores = "proveedores";
    private const string ColeccionContadores = "contadores";
    private const string IdContadorProveedores = "proveedores";

    private readonly IMongoDatabase _database;

    public MongoInicializadorProveedores(IMongoDatabase database)
    {
        _database = database;
    }

    public async Task InicializarAsync(CancellationToken ct = default)
    {
        // Migración defensiva: instalaciones antiguas guardaban el nombre de
        // usuario en la auditoría. El contrato actual exige el id numérico, así
        // que se convierte antes de leer los documentos con el tipo fuerte.
        await MigrarAuditoriaTextoAIdAsync(ct);

        var proveedores = _database.GetCollection<ProveedorDocumento>(ColeccionProveedores);
        var contadores = _database.GetCollection<ContadorDocumento>(ColeccionContadores);

        // Índice único para NIT normalizado: evita duplicados a nivel de persistencia.
        var indiceNit = new CreateIndexModel<ProveedorDocumento>(
            Builders<ProveedorDocumento>.IndexKeys.Ascending(p => p.Nit),
            new CreateIndexOptions { Unique = true, Name = "ux_proveedores_nit" });

        try
        {
            await proveedores.Indexes.CreateOneAsync(indiceNit, cancellationToken: ct);
        }
        catch (MongoCommandException)
        {
            // Si existen datos previos no normalizados/duplicados, el índice puede fallar;
            // se propaga para que el despliegue detecte la inconsistencia.
            throw;
        }

        // Backfill de auditoría para documentos creados antes de estos campos.
        DateTime ahoraBackfill = FechaBolivia.Ahora();
        await proveedores.UpdateManyAsync(
            Builders<ProveedorDocumento>.Filter.Exists(p => p.Estado, false),
            Builders<ProveedorDocumento>.Update.Set(p => p.Estado, true),
            cancellationToken: ct);
        await proveedores.UpdateManyAsync(
            Builders<ProveedorDocumento>.Filter.Exists(p => p.FechaCreacion, false),
            Builders<ProveedorDocumento>.Update.Set(p => p.FechaCreacion, ahoraBackfill),
            cancellationToken: ct);
        await proveedores.UpdateManyAsync(
            Builders<ProveedorDocumento>.Filter.Exists(p => p.UsuarioCreacion, false),
            Builders<ProveedorDocumento>.Update.Set(p => p.UsuarioCreacion, 1),
            cancellationToken: ct);

        // Sincroniza el contador con el máximo Id existente para garantizar generación sin colisiones.
        var ultimo = await proveedores.Find(FilterDefinition<ProveedorDocumento>.Empty)
            .SortByDescending(p => p.Id)
            .Limit(1)
            .FirstOrDefaultAsync(ct);

        int maxId = ultimo?.Id ?? 0;

        var filtro = Builders<ContadorDocumento>.Filter.Eq(c => c.Id, IdContadorProveedores);
        var contadorActual = await contadores.Find(filtro).FirstOrDefaultAsync(ct);
        if (contadorActual is null)
        {
            if (maxId == 0)
            {
                await SembrarDatosInicialesAsync(proveedores, contadores, ct);
                return;
            }

            await contadores.InsertOneAsync(new ContadorDocumento { Id = IdContadorProveedores, Secuencia = maxId }, cancellationToken: ct);
            return;
        }

        if (contadorActual.Secuencia < maxId)
        {
            var update = Builders<ContadorDocumento>.Update.Set(c => c.Secuencia, maxId);
            await contadores.UpdateOneAsync(filtro, update, cancellationToken: ct);
        }
    }

    private static async Task SembrarDatosInicialesAsync(
        IMongoCollection<ProveedorDocumento> proveedores,
        IMongoCollection<ContadorDocumento> contadores,
        CancellationToken ct)
    {
        // Datos de ejemplo para facilitar la verificación de listado/ordenación con varios registros.
        DateTime ahora = FechaBolivia.Ahora();
        var semilla = new[]
        {
            new ProveedorDocumento { Id = 1, RazonSocial = "Ferreteria Central SA", Nit = "100200300", Contacto = "Jorge Vargas", Telefono = "70011111", NombreResponsable = "Joel Ríos", Estado = true, FechaCreacion = ahora, UsuarioCreacion = 1 },
            new ProveedorDocumento { Id = 2, RazonSocial = "Importadora Andina Ltda", Nit = "200300400", Contacto = "Lucia Paredes", Telefono = "70022222", NombreResponsable = "Joel Ríos", Estado = true, FechaCreacion = ahora, UsuarioCreacion = 1 },
            new ProveedorDocumento { Id = 3, RazonSocial = "Distribuidora El Tornillo", Nit = "300400500", Contacto = "Pedro Chavez", Telefono = "70033333", NombreResponsable = "Joel Ríos", Estado = true, FechaCreacion = ahora, UsuarioCreacion = 1 }
        };

        await proveedores.InsertManyAsync(semilla, cancellationToken: ct);
        await contadores.InsertOneAsync(new ContadorDocumento { Id = IdContadorProveedores, Secuencia = semilla.Max(s => s.Id) }, cancellationToken: ct);
    }

    /// <summary>
    /// Convierte la auditoría heredada (nombre de usuario en texto) al id
    /// numérico del empleado. Los usuarios semilla de Keycloak/MySQL tienen
    /// identificadores conocidos; los valores desconocidos o vacíos quedan
    /// como <c>null</c> para no inventar una identidad.
    /// </summary>
    private async Task MigrarAuditoriaTextoAIdAsync(CancellationToken ct)
    {
        var coleccion = _database.GetCollection<BsonDocument>(ColeccionProveedores);

        var filtro = Builders<BsonDocument>.Filter.Or(
            Builders<BsonDocument>.Filter.Type("usuarioCreacion", BsonType.String),
            Builders<BsonDocument>.Filter.Type("usuarioModificacion", BsonType.String),
            Builders<BsonDocument>.Filter.Type("usuarioBaja", BsonType.String));

        var documentos = await coleccion.Find(filtro).ToListAsync(ct);
        if (documentos.Count == 0)
        {
            return;
        }

        foreach (BsonDocument documento in documentos)
        {
            var cambios = new BsonDocument();
            foreach (string campo in new[] { "usuarioCreacion", "usuarioModificacion", "usuarioBaja" })
            {
                if (documento.TryGetValue(campo, out BsonValue valor) && valor.IsString)
                {
                    cambios[campo] = ConvertirIdEmpleado(valor.AsString);
                }
            }

            if (cambios.ElementCount > 0)
            {
                var actualizacion = new BsonDocument("$set", cambios);
                var filtroDocumento = Builders<BsonDocument>.Filter.Eq("_id", documento["_id"]);
                await coleccion.UpdateOneAsync(filtroDocumento, actualizacion, cancellationToken: ct);
            }
        }
    }

    private static BsonValue ConvertirIdEmpleado(string? nombreUsuario)
    {
        if (string.IsNullOrWhiteSpace(nombreUsuario))
        {
            return BsonNull.Value;
        }

        string limpio = nombreUsuario.Trim();

        if (int.TryParse(limpio, out int id))
        {
            return id;
        }

        // Mapa de los usuarios sembrados históricamente en la base de usuarios.
        return limpio.ToLowerInvariant() switch
        {
            "jrios" => 1,
            "mlopez" => 2,
            "cmendoza" => 3,
            "agutierrez" => 4,
            "lfernandez" => 5,
            "sramirez" => 6,
            "dtorres" => 7,
            "lvargas" => 8,
            "pcastillo" => 9,
            "erojas" => 10,
            _ => BsonNull.Value
        };
    }
}
