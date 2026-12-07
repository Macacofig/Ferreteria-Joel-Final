using MicroServicioReportes.Aplicacion.Puertos;
using MicroServicioReportes.Aplicacion.Servicios;
using MicroServicioReportes.Dominio.Puertos;
using MicroServicioReportes.Infraestructura.Conexion;
using MicroServicioReportes.Infraestructura.Implementaciones;
using MicroServicioReportes.Infraestructura.Mensajeria;
using MicroServicioReportes.Infraestructura.Repositorios;
using MicroServicioReportes.Infraestructura.Integracion;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// ===================== Autenticación JWT (Keycloak) =====================
// Ventas reenvía el token de la sesión al consultar el comprobante, por lo que
// Reportes valida el mismo emisor. No requiere audiencia específica.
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
            RoleClaimType = "realm_access.roles",
            NameClaimType = "preferred_username"
        };
        opciones.MapInboundClaims = false;
    });

builder.Services.AddAuthorization();

// ===================== Configuración =====================
builder.Services.Configure<OpcionesRabbitMq>(
    builder.Configuration.GetSection("RabbitMq"));

// ===================== Persistencia (MySQL + Unit of Work) =====================
builder.Services.AddSingleton<IDbConnectionFactory, MySqlConnectionFactory>();
builder.Services.AddScoped<IMySqlUnitOfWork, MySqlUnitOfWork>();
builder.Services.AddScoped<IFacturaRepository, MySqlFacturaRepository>();

// ===================== Aplicación =====================
builder.Services.AddScoped<IFacturaPdfGenerator, QuestPdfFacturaGenerator>();
builder.Services.AddScoped<IFacturaService, FacturaService>();
builder.Services.AddScoped<IReportesConsultaService, ReportesConsultaService>();
builder.Services.AddScoped<IExportadorReportes, ExportadorReportes>();
builder.Services.AddTransient<BufferRespuestaReporteHandler>();
var clienteInventario = builder.Services.AddHttpClient<IFuenteInventario, FuenteInventarioHttp>(http =>
{
    http.BaseAddress = new Uri(builder.Configuration["Servicios:ProductosApiUrl"] ?? "http://localhost:5071/");
    http.Timeout = TimeSpan.FromSeconds(14);
});
clienteInventario.AddStandardResilienceHandler(ResilienciaReportes.Configurar);
clienteInventario.AddHttpMessageHandler<BufferRespuestaReporteHandler>();
var clienteVentas = builder.Services.AddHttpClient<IFuenteVentas, FuenteVentasHttp>(http =>
{
    http.BaseAddress = new Uri(builder.Configuration["Servicios:VentasApiUrl"] ?? "http://localhost:5079/");
    http.Timeout = TimeSpan.FromSeconds(14);
});
clienteVentas.AddStandardResilienceHandler(ResilienciaReportes.Configurar);
clienteVentas.AddHttpMessageHandler<BufferRespuestaReporteHandler>();

// ===================== Mensajería (consumidor de venta.completada) =====================
builder.Services.AddSingleton<ConexionRabbit>();
builder.Services.AddHostedService<RabbitConsumidor>();

// ===================== Controladores y OpenAPI =====================
builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// ===================== Health check =====================
app.MapGet("/health", () => Results.Ok(new { status = "Healthy", service = "reportes" }));

app.Run();
