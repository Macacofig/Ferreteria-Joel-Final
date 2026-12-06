using MicroServicioProveedores.Aplicacion.Modelos;
using MicroServicioProveedores.Dominio.Puertos;
using MicroServicioProveedores.Dominio.Resultados;

namespace MicroServicioProveedores.Aplicacion.CasosDeUso;

public class ObtenerProveedorCasoDeUso
{
    private readonly IRepositorioProveedores _repositorio;

    public ObtenerProveedorCasoDeUso(CreadorRepositorioBase<IRepositorioProveedores> creadorRepositorio)
    {
        _repositorio = creadorRepositorio.CrearRepositorio();
    }

    public async Task<Result<ProveedorDto>> EjecutarAsync(int id, CancellationToken ct = default)
    {
        var proveedor = await _repositorio.ObtenerPorIdAsync(id, ct);
        if (proveedor is null)
        {
            return Result.Fallo<ProveedorDto>(ErrorResultado.NoEncontrado("Proveedor no encontrado."));
        }

        return Result.OkConMensaje(
            MapeadorProveedor.ADto(proveedor),
            "Proveedor obtenido correctamente.");
    }
}
