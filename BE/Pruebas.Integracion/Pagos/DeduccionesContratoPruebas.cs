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

namespace Pruebas.Integracion.Pagos;

[Collection("Deducciones143144")]
public sealed class DeduccionesContratoPruebas
{
    private const string Ruta = "/api/Configuracion/pago/deducciones";
    private const string Valores = """{"idConfiguracionEsperada":1,"deduccionPlataformaPct":10,"deduccionIngenieroPct":5}""";
    private const string PorcentajeTexto = """{"idConfiguracionEsperada":1,"deduccionPlataformaPct":"abc","deduccionIngenieroPct":5}""";

    [Theory]
    [InlineData("GET", "", null, 1)]
    [InlineData("POST", "/validar", Valores, null)]
    [InlineData("PUT", "", Valores, 2)]
    public async Task DevuelveApiResponseYEnviaLaCuentaAlManager(string metodo, string sufijo, string? json, int? id)
    {
        var manager = new DeduccionesPrueba();
        using var factory = CrearFactory(manager);
        using var cliente = CrearCliente(factory);
        using var respuesta = await Enviar(cliente, metodo, sufijo, json);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("ok", cuerpo.GetProperty("result").GetString());
        Assert.False(string.IsNullOrWhiteSpace(cuerpo.GetProperty("message").GetString()));
        var datos = cuerpo.GetProperty("data");
        Assert.Equal(10m, datos.GetProperty("deduccionPlataformaPct").GetDecimal());
        Assert.Equal(5m, datos.GetProperty("deduccionIngenieroPct").GetDecimal());
        if (id.HasValue) Assert.Equal(id.Value, datos.GetProperty("id").GetInt32());
        Assert.Equal(12, manager.Cuenta);
        Assert.Equal(metodo, manager.Operacion);
        if (metodo == "PUT") Assert.Equal(1, manager.VersionEsperada);
    }

    [Theory]
    [InlineData("POST", "/validar", PorcentajeTexto)]
    [InlineData("PUT", "", PorcentajeTexto)]
    [InlineData("PUT", "", """{"idConfiguracionEsperada":"abc","deduccionPlataformaPct":10,"deduccionIngenieroPct":5}""")]
    [InlineData("POST", "/validar", "{")]
    [InlineData("PUT", "", "{")]
    [InlineData("POST", "/validar", "")]
    [InlineData("PUT", "", null)]
    [InlineData("PUT", "", "null")]
    public async Task CuerpoInvalidoDevuelve200SinLlamarAlManager(string metodo, string sufijo, string? json)
    {
        var manager = new DeduccionesPrueba();
        using var factory = CrearFactory(manager);
        using var cliente = CrearCliente(factory);
        using var respuesta = await Enviar(cliente, metodo, sufijo, json);

        var datos = await VerificarError(respuesta, HttpStatusCode.OK, "Los porcentajes deben ser números válidos.");
        Assert.Equal(JsonValueKind.Null, datos.ValueKind);
        Assert.Null(manager.Operacion);
    }

    [Theory]
    [InlineData("GET", "", null, null, "12", HttpStatusCode.Unauthorized)]
    [InlineData("POST", "/validar", "{", "2", "12", HttpStatusCode.Forbidden)]
    [InlineData("POST", "/validar", "{", "1", "12", HttpStatusCode.Forbidden)]
    [InlineData("PUT", "", PorcentajeTexto, "2", "12", HttpStatusCode.Forbidden)]
    [InlineData("POST", "/validar", "", "1", "12", HttpStatusCode.Forbidden)]
    [InlineData("PUT", "", null, "2", null, HttpStatusCode.Forbidden)]
    [InlineData("POST", "/validar", "{", null, "12", HttpStatusCode.Unauthorized)]
    [InlineData("PUT", "", "", null, null, HttpStatusCode.Unauthorized)]
    [InlineData("PUT", "", "{", "3", null, HttpStatusCode.Unauthorized)]
    [InlineData("GET", "", null, "3", null, HttpStatusCode.Unauthorized)]
    public async Task EncabezadosInvalidosConservanElRechazo(string metodo, string sufijo, string? json,
        string? rol, string? cuenta, HttpStatusCode esperado)
    {
        var manager = new DeduccionesPrueba();
        using var factory = CrearFactory(manager);
        using var cliente = CrearCliente(factory);
        using var respuesta = await Enviar(cliente, metodo, sufijo, json, rol, cuenta);

        Assert.Equal(esperado, respuesta.StatusCode);
        Assert.Null(manager.Operacion);
    }

    [Fact]
    public async Task ErroresDeNegocioConservanMensajeYCodigo()
    {
        var manager = new DeduccionesPrueba();
        using var factory = CrearFactory(manager);
        using var cliente = CrearCliente(factory);

        manager.Fallo = new ArgumentException("La suma no puede superar 100 %.");
        using var valido = await Enviar(cliente, "POST", "/validar", Valores);
        var datosValidacion = await VerificarError(valido, HttpStatusCode.OK, manager.Fallo.Message);
        Assert.Equal(JsonValueKind.Null, datosValidacion.ValueKind);

        manager.Fallo = new ConfiguracionPagoException(53014, "Consulte la configuración actual.", new Exception());
        using var desactualizado = await Enviar(cliente, "PUT", "", Valores);
        var datosConflicto = await VerificarError(desactualizado, HttpStatusCode.OK, manager.Fallo.Message);
        Assert.Equal(53014, datosConflicto.GetProperty("codigo").GetInt32());

        manager.Fallo = new UnauthorizedAccessException("Se requiere una cuenta de administrador activa.");
        using var sinPermiso = await Enviar(cliente, "GET", "");
        await VerificarError(sinPermiso, HttpStatusCode.Forbidden, manager.Fallo.Message);
    }

    private static WebApplicationFactory<Program> CrearFactory(DeduccionesPrueba manager) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Pruebas");
            builder.UseSetting("BaseDatos", "DeduccionesSinSql");
            builder.UseSetting("ConnectionStrings:DeduccionesSinSql", "");
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IDeduccionesPagoManager>();
                services.AddSingleton<IDeduccionesPagoManager>(manager);
            });
        });

    private static HttpClient CrearCliente(WebApplicationFactory<Program> factory) =>
        factory.CreateClient(new() { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });

    private static async Task<HttpResponseMessage> Enviar(HttpClient cliente, string metodo, string sufijo,
        string? json = null, string? rol = "3", string? cuenta = "12")
    {
        using var solicitud = new HttpRequestMessage(new HttpMethod(metodo), Ruta + sufijo);
        if (rol is not null) solicitud.Headers.Add("X-Rol-Id", rol);
        if (cuenta is not null) solicitud.Headers.Add("X-Cuenta-Id", cuenta);
        if (json is not null) solicitud.Content = new StringContent(json, Encoding.UTF8, "application/json");
        return await cliente.SendAsync(solicitud);
    }

    private static async Task<JsonElement> VerificarError(HttpResponseMessage respuesta, HttpStatusCode estado, string mensaje)
    {
        Assert.Equal(estado, respuesta.StatusCode);
        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("error", cuerpo.GetProperty("result").GetString());
        Assert.Equal(mensaje, cuerpo.GetProperty("message").GetString());
        return cuerpo.GetProperty("data");
    }

    private sealed class DeduccionesPrueba : IDeduccionesPagoManager
    {
        public int Cuenta { get; private set; }
        public string? Operacion { get; private set; }
        public int? VersionEsperada { get; private set; }
        public Exception? Fallo { get; set; }

        public void Validar(int cuenta, DeduccionesRequest? solicitud)
        {
            Registrar("POST", cuenta);
            VerificarEntrada(solicitud);
        }

        public DeduccionesPago Obtener(int cuenta)
        {
            Registrar("GET", cuenta);
            return Respuesta(1);
        }

        public DeduccionesPago Guardar(int cuenta, GuardarDeduccionesRequest? solicitud)
        {
            Registrar("PUT", cuenta);
            VerificarEntrada(solicitud);
            VersionEsperada = solicitud!.IdConfiguracionEsperada;
            return Respuesta(2);
        }

        private void Registrar(string operacion, int cuenta)
        {
            Operacion = operacion;
            Cuenta = cuenta;
            if (Fallo is not null) throw Fallo;
        }

        private static void VerificarEntrada(DeduccionesRequest? solicitud)
        {
            Assert.NotNull(solicitud);
            Assert.Equal(10m, solicitud.DeduccionPlataformaPct);
            Assert.Equal(5m, solicitud.DeduccionIngenieroPct);
        }

        private static DeduccionesPago Respuesta(int id) =>
            new() { Id = id, DeduccionPlataformaPct = 10, DeduccionIngenieroPct = 5 };
    }
}
