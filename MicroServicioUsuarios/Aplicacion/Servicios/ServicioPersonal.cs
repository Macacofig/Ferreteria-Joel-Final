using FERRETERIA__Joel.Aplicacion.Modelos;
using FERRETERIA__Joel.Dominio.Constantes;
using FERRETERIA__Joel.Dominio.Entidades;
using FERRETERIA__Joel.Dominio.Puertos;
using FERRETERIA__Joel.Dominio.Resultados;
using FERRETERIA__Joel.Infraestructura.Factories;

namespace FERRETERIA__Joel.Aplicacion.Servicios
{
    /// <summary>
    /// Gestión del personal: consulta del listado y del ciclo de vida de las
    /// cuentas (baja lógica y reactivación).
    ///
    /// <para>
    /// La baja es <em>lógica</em>: la fila no se borra nunca, se cambia su
    /// estado a <see cref="EstadoEmpleado.Inactivo"/>. De ese modo el
    /// histórico de ventas, los comprobantes y la auditoría siguen siendo
    /// trazables, y la cuenta deja de poder iniciar sesión porque el proceso
    /// de autenticación exige el estado activo. La cuenta también se
    /// deshabilita en Keycloak.
    /// </para>
    /// </summary>
    public class ServicioPersonal
    {
        private readonly CreadorRepositorio<IRepositoryEmpleado> _creadorRepositorio;
        private readonly IContextoUsuario _contextoUsuario;
        private readonly ServicioRegistroEmpleado _servicioActivacion;
        private readonly IProveedorIdentidad _identidad;
        private readonly ILogger<ServicioPersonal> _logger;
        private IRepositoryEmpleado? _repositorio;

        public ServicioPersonal(
            CreadorRepositorio<IRepositoryEmpleado> creadorRepositorio,
            IContextoUsuario contextoUsuario,
            ServicioRegistroEmpleado servicioActivacion,
            IProveedorIdentidad identidad,
            ILogger<ServicioPersonal> logger)
        {
            _creadorRepositorio = creadorRepositorio;
            _contextoUsuario = contextoUsuario;
            _servicioActivacion = servicioActivacion;
            _identidad = identidad;
            _logger = logger;
        }

        private IRepositoryEmpleado Repositorio =>
            _repositorio ??= _creadorRepositorio.CrearRepositorio();

        /// <summary>
        /// Lista el personal con la proyección sin credenciales: la contraseña
        /// y el token de activación nunca llegan a la interfaz.
        /// </summary>
        public async Task<List<Empleado>> ListarAsync()
        {
            return await Repositorio.ObtenerTodosSinCredencialesAsync();
        }

        /// <summary>
        /// Lista las cuentas pendientes de activación (sin credenciales).
        /// </summary>
        public async Task<List<Empleado>> ListarPendientesAsync()
        {
            return await Repositorio.ObtenerPendientesActivacionAsync();
        }

        /// <summary>
        /// Obtiene un empleado por id con la proyección sin credenciales.
        /// </summary>
        public async Task<Empleado?> ObtenerPorIdAsync(int idEmpleado)
        {
            return await Repositorio.ObtenerPorIdSinCredencialesAsync(idEmpleado);
        }

        /// <summary>
        /// Reenvía el enlace de activación a una cuenta pendiente (Estado -1):
        /// genera un token nuevo y vuelve a enviar el correo. Se usa cuando el
        /// enlace anterior venció o se perdió.
        /// </summary>
        public async Task<ResultadoPersonal> ReenviarActivacionAsync(
            int idEmpleado)
        {
            if (idEmpleado <= 0)
            {
                return new ResultadoPersonal
                {
                    Exitoso = false,
                    Mensaje = "El empleado indicado no es válido."
                };
            }

            ResultadoRegistro resultado =
                await _servicioActivacion.ReenviarActivacionAsync(idEmpleado);

            if (!resultado.Exitoso)
            {
                return new ResultadoPersonal
                {
                    Exitoso = false,
                    IdEmpleado = idEmpleado,
                    Mensaje = resultado.Errores.FirstOrDefault()
                        ?? "No se pudo reenviar el enlace de activación."
                };
            }

            return new ResultadoPersonal
            {
                Exitoso = true,
                IdEmpleado = idEmpleado,
                Estado = EstadoEmpleado.PendienteActivacion,
                Mensaje =
                    "Se reenvió el enlace de activación al correo del empleado."
            };
        }

        /// <summary>
        /// Da de baja a un empleado: la cuenta pasa a estado inactivo sin
        /// borrado físico y deja de poder iniciar sesión.
        /// </summary>
        public async Task<ResultadoPersonal> DarDeBajaAsync(int idEmpleado)
        {
            ResultadoPersonal resultado = await CambiarEstadoAsync(
                idEmpleado,
                EstadoEmpleado.Inactivo,
                "La cuenta fue dada de baja.");

            if (resultado.Exitoso)
            {
                await CambiarEstadoEnKeycloakAsync(idEmpleado, habilitado: false);
            }

            return resultado;
        }

        /// <summary>
        /// Reactiva una cuenta dada de baja. La cuenta vuelve a estado
        /// pendiente de activación y se le reenvía el enlace de activación al
        /// correo: el empleado debe definir de nuevo su contraseña.
        /// </summary>
        public async Task<ResultadoPersonal> ReactivarAsync(int idEmpleado)
        {
            ResultadoPersonal resultado = await CambiarEstadoAsync(
                idEmpleado,
                EstadoEmpleado.PendienteActivacion,
                "La cuenta fue reactivada y quedó pendiente de activación.");

            if (!resultado.Exitoso)
            {
                return resultado;
            }

            await CambiarEstadoEnKeycloakAsync(idEmpleado, habilitado: true);

            // Se reenvía el enlace de activación con un token nuevo para que el
            // empleado pueda definir su contraseña de nuevo.
            try
            {
                await _servicioActivacion.ReenviarActivacionAsync(idEmpleado);
            }
            catch (Exception ex)
            {
                // La reactivación ya se aplicó; si el correo falla, el
                // administrador puede reenviarlo desde la lista de pendientes.
                _logger.LogWarning(ex, "No se pudo enviar el correo de activación al reactivar la cuenta {IdEmpleado}.", idEmpleado);
            }

            return resultado;
        }

        private async Task CambiarEstadoEnKeycloakAsync(int idEmpleado, bool habilitado)
        {
            try
            {
                Empleado? empleado =
                    await Repositorio.ObtenerPorIdSinCredencialesAsync(idEmpleado);

                string? usuario = empleado?.NombreUsuario
                    ?? empleado?.CorreoElectronico;

                if (string.IsNullOrWhiteSpace(usuario))
                {
                    return;
                }

                Result resultado = await _identidad.CambiarEstadoAsync(
                    usuario, habilitado);

                if (resultado.EsFallo)
                {
                    _logger.LogWarning(
                        "No se pudo cambiar el estado de {Usuario} en Keycloak: {Error}",
                        usuario,
                        resultado.Error);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error al cambiar el estado del empleado {IdEmpleado} en Keycloak.",
                    idEmpleado);
            }
        }

        private async Task<ResultadoPersonal> CambiarEstadoAsync(
            int idEmpleado,
            sbyte nuevoEstado,
            string mensajeExito)
        {
            if (idEmpleado <= 0)
            {
                return new ResultadoPersonal
                {
                    Exitoso = false,
                    Mensaje = "El empleado indicado no es válido."
                };
            }

            if (idEmpleado == _contextoUsuario.IdEmpleado)
            {
                return new ResultadoPersonal
                {
                    Exitoso = false,
                    Mensaje =
                        "No puede cambiar el estado de su propia cuenta."
                };
            }

            bool aplicado = await Repositorio.ActualizarEstadoAsync(
                idEmpleado,
                nuevoEstado,
                _contextoUsuario.IdEmpleado);

            if (!aplicado)
            {
                return new ResultadoPersonal
                {
                    Exitoso = false,
                    IdEmpleado = idEmpleado,
                    Mensaje =
                        "El empleado no existe o ya se encuentra en ese estado."
                };
            }

            return new ResultadoPersonal
            {
                Exitoso = true,
                IdEmpleado = idEmpleado,
                Estado = nuevoEstado,
                Mensaje = mensajeExito
            };
        }
    }
}
