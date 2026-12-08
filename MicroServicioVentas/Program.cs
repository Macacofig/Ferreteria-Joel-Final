using MicroServicioVentas.Aplicacion.Puertos;
using MicroServicioVentas.Aplicacion.Servicios;
using MicroServicioVentas.Dominio.Constantes;
using MicroServicioVentas.Dominio.EstrategiasDescuento;
using MicroServicioVentas.Dominio.Fabricas;
using MicroServicioVentas.Dominio.Puertos;
using MicroServicioVentas.Dominio.Resultados;
using MicroServicioVentas.Infraestructura.Conexion;
using MicroServicioVentas.Infraestructura.Fabricas;
using MicroServicioVentas.Infraestructura.Integracion;
using MicroServicioVentas.Infraestructura.Mensajeria;
using MicroServicioVentas.Infraestructura.Repositorios;
using MicroServicioVentas.Servicios;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using System.Text.Json;
using System.Security.Claims;

var builder = WebApplication.CreateBuilder(args);

// ===================== Configuración =====================
builder.Services.Configure<OpcionesRabbitMq>(builder.Configuration.GetSection("RabbitMq"));
builder.Services.Configure<OpcionesSaga>(builder.Configuration.GetSection("Saga"));
builder.Services.AddSingleton(
    builder.Configuration.GetSection("Descuentos:Cantidad").Get<OpcionesDescuentoCantidad>() ?? new OpcionesDescuentoCantidad());
builder.Services.AddSingleton(
    builder.Configuration.GetSection("Descuentos:Marcas").Get<OpcionesDescuentoMarcas>() ?? new OpcionesDescuentoMarcas());

// ===================== Autenticación JWT (Keycloak) =====================
string[] emisoresValidos = builder.Configuration["Keycloak:ValidIssuers"]?
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
    ?? [builder.Configuration["Keycloak:ValidIssuer"] ?? "http://localhost:8081/realms/ferreteria"];

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opciones =>
    {
        opciones.Authority = builder.Configuration["Keycloak:Authority"];

        string? metadata = builder.Configuration["Keycloak:MetadataAddress"];

        if (!string.IsNullOrWhiteSpace(metadata))
        {
            opciones.MetadataAddress = metadata;
        }
        opciones.RequireHttpsMetadata = false;
        opciones.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuers = emisoresValidos,
            ValidateAudience = false,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            NameClaimType = ClaimTypes.Name,
            RoleClaimType = ClaimTypes.Role
        };
        opciones.MapInboundClaims = false;

        opciones.Events = new JwtBearerEvents
        {
            OnTokenValidated = contexto =>
            {
                if (contexto.Principal?.Identity is not ClaimsIdentity identidad)
                {
                    contexto.Fail("El token no contiene una identidad válida.");
                    return Task.CompletedTask;
                }

                // Keycloak entrega los roles del realm en realm_access.roles.
                // Se copian como ClaimTypes.Role para que [Authorize(Roles=...)] funcione.
                string? accesoRealm = identidad.FindFirst("realm_access")?.Value;
                if (!string.IsNullOrWhiteSpace(accesoRealm))
                {
                    try
                    {
                        using JsonDocument documento = JsonDocument.Parse(accesoRealm);
                        if (documento.RootElement.TryGetProperty("roles", out JsonElement roles)
                            && roles.ValueKind == JsonValueKind.Array)
                        {
                            foreach (JsonElement rol in roles.EnumerateArray())
                            {
                                if (rol.ValueKind != JsonValueKind.String)
                                {
                                    continue;
                                }

                                string? valor = rol.GetString();
                                if (!string.IsNullOrWhiteSpace(valor)
                                    && !identidad.HasClaim(ClaimTypes.Role, valor))
                                {
                                    identidad.AddClaim(new Claim(ClaimTypes.Role, valor));
                                }
                            }
                        }
                    }
                    catch (JsonException)
                    {
                        // Si el claim no es JSON válido, se continúa sin roles de realm.
                    }
                }

                string? nombre = identidad.FindFirst("preferred_username")?.Value
                    ?? identidad.FindFirst("name")?.Value;

                if (!string.IsNullOrWhiteSpace(nombre)
                    && !identidad.HasClaim(c => c.Type == ClaimTypes.Name))
                {
                    identidad.AddClaim(new Claim(ClaimTypes.Name, nombre));
                }

                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization(opciones =>
{
    opciones.AddPolicy("AdministradorOEmpleado", politica =>
        politica.RequireRole(RolesSistema.Administrador, RolesSistema.EmpleadoVenta));
});

builder.Services.AddHttpContextAccessor();

// ===================== HttpClients hacia otros microservicios =====================
string clientesUrl = builder.Configuration["Servicios:ClientesApiUrl"] ?? "http://localhost:5073";
string productosUrl = builder.Configuration["Servicios:ProductosApiUrl"] ?? "http://localhost:5071";
string reportesUrl = builder.Configuration["Servicios:ReportesApiUrl"] ?? "http://localhost:5080";

builder.Services.AddHttpClient<IClientesConsulta, ClientesConsultaHttp>(c =>
{
    c.BaseAddress = new Uri(clientesUrl);
    c.DefaultRequestHeaders.Add("Accept", "application/json");
    c.Timeout = TimeSpan.FromSeconds(10);
});

builder.Services.AddHttpClient<IProductosConsulta, ProductosConsultaHttp>(c =>
{
    c.BaseAddress = new Uri(productosUrl);
    c.DefaultRequestHeaders.Add("Accept", "application/json");
    c.Timeout = TimeSpan.FromSeconds(10);
});

builder.Services.AddHttpClient<IReportesConsulta, ReportesConsultaHttp>(c =>
{
    c.BaseAddress = new Uri(reportesUrl);
    c.DefaultRequestHeaders.Add("Accept", "application/json");
    c.Timeout = TimeSpan.FromSeconds(15);
});

// ===================== Persistencia (ADO.NET + Factory Method) =====================
builder.Services.AddSingleton<IDbConnectionFactory, MySqlConnectionFactory>();
builder.Services.AddScoped<IMySqlUnitOfWork, MySqlUnitOfWork>();
builder.Services.AddScoped<IUnidadDeTrabajo>(sp => sp.GetRequiredService<IMySqlUnitOfWork>());

builder.Services.AddScoped<CreadorRepositorio<IRepositorioVenta>, CreadorRepositorioVenta>();
builder.Services.AddScoped<CreadorRepositorio<IRepositorioOutbox>, CreadorRepositorioOutbox>();
builder.Services.AddScoped<CreadorRepositorio<IRepositorioSaga>, CreadorRepositorioSaga>();
builder.Services.AddScoped<CreadorRepositorio<IRepositorioIdempotencia>, CreadorRepositorioIdempotencia>();

// ===================== Dominio: Estrategias y Fábrica (Strategy + Factory Method) =====================
builder.Services.AddScoped<IEstrategiaDescuento, DescuentoPorCantidadYPrecio>();
builder.Services.AddScoped<IEstrategiaDescuento, DescuentoPorMarcas>();
builder.Services.AddScoped<FabricaEstrategiasDescuento>();

// ===================== Aplicación: Casos de uso =====================
builder.Services.AddScoped<ICalculadoraVenta, CalculadoraVenta>();
builder.Services.AddScoped<IGestorActualizacionStock, GestorActualizacionStock>();
builder.Services.AddScoped<IProcesoRegistroVenta, ProcesoRegistroVenta>();
builder.Services.AddScoped<IProcesoAnulacionVenta, ProcesoAnulacionVenta>();
builder.Services.AddScoped<ISagaOrquestador, SagaOrquestador>();
builder.Services.AddSingleton<IEsperaSagas, EsperaSagas>();
builder.Services.AddScoped<IServicioIntegracion, ServicioIntegracion>();
builder.Services.AddScoped<IServicioVentas, ServicioVentas>();
builder.Services.AddScoped<IContextoUsuario, ContextoUsuarioJwt>();

// ===================== Infraestructura: Mensajería =====================
builder.Services.AddSingleton<ConexionRabbit>();
builder.Services.AddHostedService<RabbitConsumidor>();
builder.Services.AddHostedService<OutboxPublicador>();
builder.Services.AddHostedService<SagaRecuperador>();

// ===================== Controladores y OpenAPI =====================
builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// ===================== Health checks =====================
app.MapGet("/health", () => Results.Ok(new { status = "Healthy", service = "ventas" }));

app.Run();

// ===================== Servicios internos =====================
namespace MicroServicioVentas.Servicios
{
    /// <summary>Adaptador del puerto IContextoUsuario desde el JWT validado.</summary>
    public sealed class ContextoUsuarioJwt : IContextoUsuario
    {
        private readonly IHttpContextAccessor _accesor;

        public ContextoUsuarioJwt(IHttpContextAccessor accesor)
        {
            _accesor = accesor;
        }

        private ClaimsPrincipal? Usuario => _accesor.HttpContext?.User;

        public int? IdEmpleadoActual =>
            int.TryParse(Usuario?.FindFirstValue("id_empleado"), out int id) ? id : null;

        public string NombreUsuarioActual =>
            Usuario?.FindFirstValue(ClaimTypes.Name)
            ?? Usuario?.Identity?.Name
            ?? Usuario?.FindFirstValue("preferred_username")
            ?? string.Empty;
    }
}