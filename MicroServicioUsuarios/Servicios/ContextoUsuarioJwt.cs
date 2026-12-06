using System.Security.Claims;
using FERRETERIA__Joel.Dominio.Puertos;

namespace FERRETERIA__Joel.Servicios
{
    /// <summary>
    /// Resuelve la identidad del empleado a partir del JWT validado. Es el
    /// adaptador del puerto <see cref="IContextoUsuario"/> dentro de la API.
    /// </summary>
    public class ContextoUsuarioJwt : IContextoUsuario
    {
        private readonly IHttpContextAccessor _accesor;

        public ContextoUsuarioJwt(IHttpContextAccessor accesor)
        {
            _accesor = accesor;
        }

        private ClaimsPrincipal? Usuario =>
            _accesor.HttpContext?.User;

        public int IdEmpleado =>
            int.TryParse(
                Usuario?.FindFirstValue("id_empleado"),
                out int id)
                ? id
                : 0;

        /// <summary>
        /// Nombre para mostrar del empleado autenticado. Keycloak envía el
        /// nombre completo en el claim <c>name</c> y el identificador en
        /// <c>preferred_username</c>; el mapeo automático de ASP.NET no siempre
        /// convierte <c>name</c> en <see cref="ClaimTypes.Name"/>, por lo que se
        /// consultan ambos claims antes de rendirse. Así la bitácora siempre
        /// puede mostrar quién realizó la operación.
        /// </summary>
        public string NombreCompleto =>
            Usuario?.FindFirstValue(ClaimTypes.Name)
            ?? Usuario?.FindFirstValue("name")
            ?? Usuario?.Identity?.Name
            ?? Usuario?.FindFirstValue("preferred_username")
            ?? string.Empty;

        public string Rol =>
            Usuario?.FindFirstValue(ClaimTypes.Role)
            ?? string.Empty;

        public string? NombreUsuario =>
            Usuario?.FindFirstValue("preferred_username");
    }
}

