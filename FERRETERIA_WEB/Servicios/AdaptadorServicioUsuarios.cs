namespace FERRETERIA__Joel.Servicios
{
    /// <summary>
    /// Adapter de objetos del microservicio de usuarios.
    ///
    /// <para>
    /// Envuelve a <see cref="UsuariosApiCliente"/> (el <em>adaptee</em>): el
    /// cliente HTTP que conoce la URL del ApiGateway, las rutas <c>api/usuarios/**</c>
    /// y el contrato <see cref="RespuestaApi{T}"/>. El adaptador ofrece a las
    /// páginas Razor el contrato del front (<see cref="IServicioUsuarios"/>), de
    /// modo que la UI, las restricciones por rol y el control de URL no cambian.
    /// </para>
    /// </summary>
    public class AdaptadorServicioUsuarios : IServicioUsuarios
    {
        private readonly UsuariosApiCliente _adaptee;

        public AdaptadorServicioUsuarios(UsuariosApiCliente adaptee)
        {
            _adaptee = adaptee;
        }

        // ---------------------------------------------------------------------
        // IServicioUsuarios: contrato que consumen las páginas Razor.
        // El adaptador delega en el adaptee sin alterar la semántica de la UI.
        // ---------------------------------------------------------------------

        public Task<RespuestaApi<LoginApiRespuesta>> LoginAsync(
            string identificador,
            string contrasena,
            CancellationToken cancelacion = default) =>
            _adaptee.LoginAsync(identificador, contrasena, cancelacion);

        public Task<RespuestaApi<object>> LogoutAsync(
            string? token,
            CancellationToken cancelacion = default) =>
            _adaptee.LogoutAsync(token, cancelacion);

        public Task<UsuarioApi?> MeAsync(
            string? token,
            CancellationToken cancelacion = default) =>
            _adaptee.MeAsync(token, cancelacion);

        public Task<RespuestaApi<List<UsuarioApi>>> ListarAsync(
            string? token,
            CancellationToken cancelacion = default) =>
            _adaptee.ListarAsync(token, cancelacion);

        public Task<RespuestaApi<List<UsuarioApi>>> PendientesAsync(
            string? token,
            CancellationToken cancelacion = default) =>
            _adaptee.PendientesAsync(token, cancelacion);

        public Task<RespuestaApi<UsuarioApi>> ObtenerAsync(
            string? token,
            int idEmpleado,
            CancellationToken cancelacion = default) =>
            _adaptee.ObtenerAsync(token, idEmpleado, cancelacion);

        public Task<RespuestaApi<CrearUsuarioApiRespuesta>> CrearAsync(
            string? token,
            CrearUsuarioApi solicitud,
            CancellationToken cancelacion = default) =>
            _adaptee.CrearAsync(token, solicitud, cancelacion);

        public Task<RespuestaApi<UsuarioApi>> ActualizarAsync(
            string? token,
            int idEmpleado,
            ActualizarUsuarioApi solicitud,
            CancellationToken cancelacion = default) =>
            _adaptee.ActualizarAsync(token, idEmpleado, solicitud, cancelacion);

        public Task<RespuestaApi<object>> DarDeBajaAsync(
            string? token,
            int idEmpleado,
            CancellationToken cancelacion = default) =>
            _adaptee.DarDeBajaAsync(token, idEmpleado, cancelacion);

        public Task<RespuestaApi<object>> ReactivarAsync(
            string? token,
            int idEmpleado,
            CancellationToken cancelacion = default) =>
            _adaptee.ReactivarAsync(token, idEmpleado, cancelacion);

        public Task<RespuestaApi<object>> ReenviarActivacionAsync(
            string? token,
            int idEmpleado,
            CancellationToken cancelacion = default) =>
            _adaptee.ReenviarActivacionAsync(token, idEmpleado, cancelacion);

        public Task<RespuestaApi<ActivacionApiResultado>> ValidarActivacionAsync(
            string tokenActivacion,
            CancellationToken cancelacion = default) =>
            _adaptee.ValidarActivacionAsync(tokenActivacion, cancelacion);

        public Task<RespuestaApi<ActivacionApiResultado>> ActivarAsync(
            string tokenActivacion,
            string contrasena,
            string confirmarContrasena,
            CancellationToken cancelacion = default) =>
            _adaptee.ActivarAsync(
                tokenActivacion, contrasena, confirmarContrasena, cancelacion);

        public Task<RespuestaApi<CambioContrasenaApiRespuesta>> CambiarContrasenaAsync(
            string? token,
            CambioContrasenaApi solicitud,
            CancellationToken cancelacion = default) =>
            _adaptee.CambiarContrasenaAsync(token, solicitud, cancelacion);

        public Task<RespuestaApi<object>> VerificarContrasenaActualAsync(
            string? token,
            string contrasenaActual,
            CancellationToken cancelacion = default) =>
            _adaptee.VerificarContrasenaActualAsync(
                token, contrasenaActual, cancelacion);

        public Task<RespuestaApi<object>> RegistrarBitacoraAsync(
            string? token,
            RegistroBitacoraApi solicitud,
            CancellationToken cancelacion = default) =>
            _adaptee.RegistrarBitacoraAsync(token, solicitud, cancelacion);

        public Task<RespuestaApi<List<BitacoraApi>>> ListarBitacoraAsync(
            string? token,
            int limite = 100,
            CancellationToken cancelacion = default) =>
            _adaptee.ListarBitacoraAsync(token, limite, cancelacion);

        // ---------------------------------------------------------------------
        // Traducción de contratos
        // ---------------------------------------------------------------------

        private static string Mensaje<T>(RespuestaApi<T> respuesta)
        {
            if (!string.IsNullOrWhiteSpace(respuesta.Mensaje))
            {
                return respuesta.Mensaje;
            }

            return respuesta.Errores.FirstOrDefault()
                ?? "Ocurrió un error al procesar la solicitud.";
        }
    }
}
