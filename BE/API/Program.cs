using AppLogic;
using API.Seguridad;
using API.Services;
using DataAccess.Dao;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// conexión a la base: "BaseDatos" elige la cadena (por ejemplo Azure) y si no viene se usa DefaultConnection
// cada uno pone la suya en sus user-secrets, así no se suben claves al repo
var baseDatos = builder.Configuration["BaseDatos"];
var nombreCadena = string.IsNullOrWhiteSpace(baseDatos) ? "DefaultConnection" : baseDatos;
SqlDao.Configurar(builder.Configuration.GetConnectionString(nombreCadena) ?? string.Empty);
Console.WriteLine($"[BASE] El API usa la cadena de conexión: {nombreCadena}");

// cors: solo el sitio (otro puerto) puede llamar al API desde el navegador
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins(builder.Configuration.GetSection("Sitio:Origenes").Get<string[]>() ?? []);
        policy.AllowAnyHeader();
        policy.AllowAnyMethod();
    });
});

// correo: con la cadena de Azure Communication Services el código llega al correo, sin ella sale en la consola
var cadenaCorreo = builder.Configuration["Correo:ConnectionString"];
var remitenteCorreo = builder.Configuration["Correo:Remitente"];
var enviarReal = builder.Configuration.GetValue("Correo:EnviarReal", true);
if (enviarReal && !string.IsNullOrWhiteSpace(cadenaCorreo) && !string.IsNullOrWhiteSpace(remitenteCorreo))
{
    Console.WriteLine("[CORREO] Los códigos OTP se envían por correo (Azure Communication Services).");
    builder.Services.AddSingleton<ICorreoConnector>(new CorreoConnector(cadenaCorreo, remitenteCorreo));
}
else
{
    Console.WriteLine("[CORREO] Sin cadena de correo: los códigos OTP se muestran en esta consola.");
    builder.Services.AddSingleton<ICorreoConnector, CorreoDesarrolloConnector>();
}

// singleton porque guarda el id del último código emitido
builder.Services.AddSingleton<ITokenOtpManager, TokenOtpManager>();
builder.Services.AddSingleton<ICuentaAccesoManager, CuentaAccesoManager>();
builder.Services.AddSingleton<IDeclaracionManager, DeclaracionManager>();
builder.Services.AddSingleton<IAsignacionManager, AsignacionManager>();
builder.Services.AddSingleton<IDeduccionesPagoManager, DeduccionesPagoManager>();
builder.Services.AddSingleton<IConfiguracionPagoManager, ConfiguracionPagoManager>();
builder.Services.AddSingleton<IRolManager, RolManager>();
builder.Services.AddSingleton<IDeclaracionVersionTecnicaManager, DeclaracionVersionTecnicaManager>();
builder.Services.AddSingleton<IEvaluacionManager, EvaluacionManager>();
builder.Services.AddSingleton<IPlanPagoManager, PlanPagoManager>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IPagoMensualManager, PagoMensualManager>();
builder.Services.AddHostedService<PagosMensualesService>();
builder.Services.AddSingleton<IEvaluacionFormularioManager, EvaluacionFormularioManager>();
builder.Services.AddSingleton<IUsuarioGestionManager, UsuarioGestionManager>();
builder.Services.AddSingleton<IBitacoraManager, BitacoraManager>();
builder.Services.AddSingleton<IPanelManager, PanelManager>();
builder.Services.AddSingleton<IConsultaFincaManager, ConsultaFincaManager>();
builder.Services.AddSingleton<ICatalogoManager, CatalogoManager>();
builder.Services.AddSingleton<ISimuladorManager, SimuladorManager>();
builder.Services.AddSingleton<IHistorialConfiguracionManager, HistorialConfiguracionManager>();
builder.Services.AddSingleton<TokenAcceso>();
builder.Services.AddSingleton<ControlIntentos>();
builder.Services.AddSingleton<IReporteFinancieroManager, ReporteFinancieroManager>();

// 1. Agregar soporte para Controladores
builder.Services.AddControllers();

// 2. Swagger con el token de sesión: se obtiene en POST api/Usuario/login
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Semilla Digital API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "Token que devuelve api/Usuario/login",
        In = ParameterLocation.Header,
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// 3. Entorno de desarrollo
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Semilla Digital API v1");
    });
}

app.UseHttpsRedirection();

app.UseCors();

// la cuenta y el rol salen del token firmado, no de lo que mande el cliente
app.UseMiddleware<IdentidadTokenMiddleware>();

app.UseAuthorization();

// 4. Mapear rutas hacia controladores
app.MapControllers();

app.Run();

// permite que las pruebas de integración levanten el API en memoria
public partial class Program { }
