using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using AppLogic;
using DTO;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Pruebas.Integracion.Visitas;

public class Resolucion87ContratoPruebas
{
    private sealed class ManagerPrueba : IEvaluacionManager
    {
        public int Llamadas { get; private set; }
        public Func<ResolucionEvaluacion, DictamenEvaluacion> Guardar { get; set; }
            = datos => new() { Id = 87, IdAsignacion = datos.IdAsignacion, Resultado = datos.Resultado, EstadoPropiedad = datos.Resultado };
        public Func<int, int, DictamenEvaluacion?> Consultar { get; set; }
            = (asignacion, _) => new() { Id = 87, IdAsignacion = asignacion, Resultado = "Aprobada" };
        public DictamenEvaluacion RegistrarResolucion(ResolucionEvaluacion datos) { Llamadas++; return Guardar(datos); }
        public DictamenEvaluacion? ObtenerResolucion(int asignacion, int cuenta) { Llamadas++; return Consultar(asignacion, cuenta); }
    }

    private static WebApplicationFactory<Program> Factory(ManagerPrueba manager)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "API", "API.csproj"))) dir = dir.Parent;
        if (dir is null) throw new InvalidOperationException("No se encontro API.");
        return new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseContentRoot(Path.Combine(dir.FullName, "API"));
            b.ConfigureTestServices(s => { s.RemoveAll<IEvaluacionManager>(); s.AddSingleton<IEvaluacionManager>(manager); });
        });
    }

    private static async Task<HttpResponseMessage> Enviar(HttpClient cliente, bool consultar = false,
        string? rol = "2", string? cuenta = "11", string? json = "{\"idAsignacion\":20,\"resultado\":\"Aprobada\"}",
        string asignacion = "20")
    {
        using var solicitud = new HttpRequestMessage(consultar ? HttpMethod.Get : HttpMethod.Post,
            consultar ? $"/api/Visita/ObtenerResolucion/{asignacion}" : "/api/Visita/RegistrarResolucion");
        if (rol is not null) solicitud.Headers.Add("X-Rol-Id", rol);
        if (cuenta is not null) solicitud.Headers.Add("X-Cuenta-Id", cuenta);
        if (!consultar && json is not null) solicitud.Content = new StringContent(json, Encoding.UTF8, "application/json");
        return await cliente.SendAsync(solicitud);
    }

    private static HttpClient Client(WebApplicationFactory<Program> factory)
        => factory.CreateClient(new() { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });

    [Theory]
    [InlineData("Aprobada")]
    [InlineData("Rechazada")]
    public async Task Resolver_ConservaRutaCuentaYFormatoDelPr45(string decision)
    {
        var manager = new ManagerPrueba
        {
            Guardar = datos =>
            {
                Assert.Equal(11, datos.IdCuentaIngeniero);
                Assert.Equal(20, datos.IdAsignacion);
                return DictamenPrueba(datos.Resultado);
            }
        };
        using var factory = Factory(manager); using var cliente = Client(factory);
        using var respuesta = await Enviar(cliente, json: JsonSerializer.Serialize(new
        { idAsignacion = 20, resultado = decision, motivoRechazo = decision == "Rechazada" ? "Motivo de prueba" : null, idCuentaIngeniero = 999 }));
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("ok", cuerpo.GetProperty("result").GetString());
        Assert.Equal(87, cuerpo.GetProperty("data").GetProperty("idVersionTecnica").GetInt32());
        Assert.Equal(decision, cuerpo.GetProperty("data").GetProperty("estadoPropiedad").GetString());
        VerificarTrazabilidad(cuerpo.GetProperty("data"));
    }

    [Theory]
    [InlineData("2")]
    [InlineData("3")]
    public async Task ConsultarResolucion_EnviaIdentidadParaValidarPermisos(string rol)
    {
        var manager = new ManagerPrueba { Consultar = (asignacion, cuenta) =>
        { Assert.Equal(20, asignacion); Assert.Equal(11, cuenta); return DictamenPrueba("Aprobada"); } };
        using var factory = Factory(manager); using var cliente = Client(factory);
        using var respuesta = await Enviar(cliente, consultar: true, rol: rol);
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("ok", cuerpo.GetProperty("result").GetString());
        VerificarTrazabilidad(cuerpo.GetProperty("data"));
    }

    [Fact]
    public async Task SinResolucion_DevuelveErrorControlado()
    {
        var manager = new ManagerPrueba { Consultar = (_, _) => null };
        using var factory = Factory(manager); using var cliente = Client(factory);
        using var respuesta = await Enviar(cliente, consultar: true);
        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("error", cuerpo.GetProperty("result").GetString());
        Assert.Equal(51807, cuerpo.GetProperty("data").GetProperty("codigo").GetInt32());
    }

    [Theory]
    [InlineData(51801, 200)]
    [InlineData(51802, 403)]
    [InlineData(51803, 200)]
    [InlineData(51804, 200)]
    [InlineData(51805, 200)]
    [InlineData(51806, 200)]
    [InlineData(51807, 200)]
    [InlineData(51830, 200)]
    [InlineData(51831, 200)]
    [InlineData(51832, 200)]
    public async Task ErrorDeResolucion_ConservaCodigoYApiResponse(int codigo, int estado)
    {
        var manager = new ManagerPrueba { Guardar = _ => throw new VersionTecnicaException(codigo, "Error controlado", new Exception("Interno")) };
        using var factory = Factory(manager); using var cliente = Client(factory);
        using var respuesta = await Enviar(cliente);
        Assert.Equal((HttpStatusCode)estado, respuesta.StatusCode);
        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("error", cuerpo.GetProperty("result").GetString());
        Assert.Equal(codigo, cuerpo.GetProperty("data").GetProperty("codigo").GetInt32());
    }

    [Theory]
    [InlineData(null, "11", 401)]
    [InlineData("1", "11", 403)]
    [InlineData("3", "11", 403)]
    [InlineData("2", null, 401)]
    public async Task SinPermisos_NoResuelve(string? rol, string? cuenta, int estado)
    {
        var manager = new ManagerPrueba();
        using var factory = Factory(manager); using var cliente = Client(factory);
        using var respuesta = await Enviar(cliente, rol: rol, cuenta: cuenta);
        Assert.Equal((HttpStatusCode)estado, respuesta.StatusCode);
        Assert.Equal(0, manager.Llamadas);
    }

    [Theory]
    [InlineData("{\"idAsignacion\":20}")]
    [InlineData("{\"idAsignacion\":20,\"resultado\":\"Pendiente\"}")]
    [InlineData("{\"idAsignacion\":0,\"resultado\":\"Aprobada\"}")]
    [InlineData("{")]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("""{"idAsignacion":"texto","resultado":"Aprobada"}""")]
    [InlineData("""{"idAsignacion":20,"resultado":"Aprobada","idCuentaResponsable":999}""")]
    [InlineData("""{"idAsignacion":20,"resultado":"Aprobada","fechaDecision":"2000-01-01"}""")]
    [InlineData("""{"idAsignacion":20,"resultado":"Aprobada","fechaEvaluacion":"2000-01-01"}""")]
    [InlineData("""{"idAsignacion":20,"resultado":"Aprobada","fechaBorrador":"2000-01-01"}""")]
    public async Task EntradaInvalida_NoResuelveYConservaApiResponse(string? json)
    {
        var manager = new ManagerPrueba();
        using var factory = Factory(manager); using var cliente = Client(factory);
        using var respuesta = await Enviar(cliente, json: json);
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("error", cuerpo.GetProperty("result").GetString());
        Assert.Equal(0, manager.Llamadas);
    }

    [Fact]
    public async Task ConsultaConIdentificadorInvalido_ConservaApiResponse()
    {
        var manager = new ManagerPrueba();
        using var factory = Factory(manager); using var cliente = Client(factory);
        using var respuesta = await Enviar(cliente, consultar: true, asignacion: "texto");
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("error", cuerpo.GetProperty("result").GetString());
        Assert.Equal(0, manager.Llamadas);
    }

    [Fact]
    public async Task CuentaAusenteConCuerpoInvalido_Conserva401()
    {
        var manager = new ManagerPrueba();
        using var factory = Factory(manager); using var cliente = Client(factory);
        using var respuesta = await Enviar(cliente, cuenta: null, json: "{");
        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
        Assert.Equal(0, manager.Llamadas);
    }

    private static readonly DateTime FechaDecision = new(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);

    private static DictamenEvaluacion DictamenPrueba(string resultado) => new()
    {
        Id = 87, IdAsignacion = 20, IdDeclaracion = 41, IdPropiedad = 42,
        IdCuentaResponsable = 11, FechaBorrador = FechaDecision.AddMinutes(-5),
        FechaDecision = FechaDecision, FechaEvaluacion = FechaDecision,
        Resultado = resultado, EstadoPropiedad = resultado
    };

    private static void VerificarTrazabilidad(JsonElement datos)
    {
        Assert.Equal(11, datos.GetProperty("idCuentaResponsable").GetInt32());
        Assert.Equal(41, datos.GetProperty("idDeclaracion").GetInt32());
        Assert.Equal(42, datos.GetProperty("idPropiedad").GetInt32());
        Assert.Equal(FechaDecision, datos.GetProperty("fechaDecision").GetDateTime());
        Assert.Equal(FechaDecision.AddMinutes(-5), datos.GetProperty("fechaBorrador").GetDateTime());
    }

    [Fact]
    public void Manager_RechazoSinMotivo_NoAccedeASql()
        => Assert.Throws<ArgumentException>(() => new EvaluacionManager().RegistrarResolucion(new()
        { IdAsignacion = 20, IdCuentaIngeniero = 11, Resultado = "Rechazada" }));

    [Fact]
    public void Manager_HectareasConMasDeCuatroDecimales_NoAccedeASql()
        => Assert.Throws<ArgumentException>(() => new EvaluacionManager().RegistrarResolucion(new()
        { IdAsignacion = 20, IdCuentaIngeniero = 11, Resultado = "Aprobada", HectareasValidadas = 12.34567m }));

    [Fact]
    public void Manager_HectareasFueraDeRango_NoAccedeASql()
        => Assert.Throws<ValidationException>(() => new EvaluacionManager().RegistrarResolucion(new()
        { IdAsignacion = 20, IdCuentaIngeniero = 11, Resultado = "Aprobada", HectareasValidadas = -1 }));

    [Theory]
    [InlineData("es-CR")]
    [InlineData("en-US")]
    public void Hectareas_ValidaElMismoRangoIndependientementeDelIdioma(string idioma)
    {
        var anterior = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = new(idioma);
            var datos = new VersionTecnicaRequest { IdAsignacion = 20, HectareasValidadas = 0.1234m };
            Validator.ValidateObject(datos, new ValidationContext(datos), true);
            datos.HectareasValidadas = 100000000m;
            Assert.Throws<ValidationException>(() => Validator.ValidateObject(datos, new ValidationContext(datos), true));
        }
        finally { System.Globalization.CultureInfo.CurrentCulture = anterior; }
    }
}
