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
public sealed class ConfiguracionPagoContratoPruebas
{
    private const string Ruta = "/api/Configuracion/pago/";
    private const string TarifaValida = """{"idConfiguracionEsperada":7,"tarifaPorHectarea":100.1234}""";
    private const string BonosValidos = """{"idConfiguracionEsperada":7,"bonificacionBosquePrimarioPct":1,"bonificacionBosqueSecundarioPct":2,"bonificacionPlantacionPct":3,"bonificacionRiosQuebradasPct":4,"bonificacionPorNacientePct":5,"bonificacionPendienteInclinadaPct":6,"bonificacionPendienteMuyInclinadaPct":7,"topeBonificacionPct":8}""";

    [Theory]
    [InlineData("vigente", null)]
    [InlineData("tarifa", TarifaValida)]
    [InlineData("bonificaciones", BonosValidos)]
    public async Task RespetaElContratoDeExito(string ruta, string? json)
    {
        var manager = new ConfiguracionPrueba();
        using var factory = Factory(manager);
        using var cliente = Cliente(factory);
        using var respuesta = await Enviar(cliente, ruta, json);
        var cuerpo = await Leer(respuesta, HttpStatusCode.OK, "ok");
        Assert.Equal(8, cuerpo.GetProperty("data").GetProperty("id").GetInt32());
        Assert.Equal(12, manager.Cuenta);
        Assert.Equal(ruta, manager.Operacion);
    }

    [Theory]
    [InlineData("tarifa", "{")]
    [InlineData("bonificaciones", "{")]
    [InlineData("tarifa", "")]
    [InlineData("bonificaciones", null)]
    [InlineData("tarifa", """{"idConfiguracionEsperada":7,"tarifaPorHectarea":"abc"}""")]
    [InlineData("bonificaciones", """{"idConfiguracionEsperada":"abc"}""")]
    [InlineData("bonificaciones", """{"idConfiguracionEsperada":7,"topeBonificacionPct":"abc"}""")]
    public async Task CuerpoInvalidoDevuelve200SinInvocarManager(string ruta, string? json)
    {
        var manager = new ConfiguracionPrueba();
        using var factory = Factory(manager);
        using var cliente = Cliente(factory);
        using var respuesta = await Enviar(cliente, ruta, json);
        var cuerpo = await Leer(respuesta, HttpStatusCode.OK, "error");
        Assert.Equal(JsonValueKind.Null, cuerpo.GetProperty("data").ValueKind);
        Assert.Null(manager.Operacion);
    }

    [Theory]
    [InlineData(null, "12", HttpStatusCode.Unauthorized)]
    [InlineData("3", null, HttpStatusCode.Unauthorized)]
    [InlineData("2", "12", HttpStatusCode.Forbidden)]
    public async Task PermisosTienenPrioridadSobreUnCuerpoInvalido(string? rol, string? cuenta, HttpStatusCode esperado)
    {
        var manager = new ConfiguracionPrueba();
        using var factory = Factory(manager);
        using var cliente = Cliente(factory);
        using var respuesta = await Enviar(cliente, "tarifa", "{", rol, cuenta);
        Assert.Equal(esperado, respuesta.StatusCode);
        Assert.Null(manager.Operacion);
    }

    [Fact]
    public async Task ConservaLosErroresControladosYOcultaDetallesInternos()
    {
        var manager = new ConfiguracionPrueba();
        using var factory = Factory(manager);
        using var cliente = Cliente(factory);

        manager.Error = new ArgumentException("La tarifa debe ser positiva.");
        using var invalida = await Enviar(cliente, "tarifa", TarifaValida);
        Assert.Equal(manager.Error.Message, (await Leer(invalida, HttpStatusCode.OK, "error")).GetProperty("message").GetString());

        manager.Error = new ConfiguracionPagoException(53014, "Consulte la versión vigente.", new Exception());
        using var obsoleta = await Enviar(cliente, "bonificaciones", BonosValidos);
        Assert.Equal(53014, (await Leer(obsoleta, HttpStatusCode.OK, "error")).GetProperty("data").GetProperty("codigo").GetInt32());

        manager.Error = new UnauthorizedAccessException("Cuenta no habilitada.");
        using var cuenta = await Enviar(cliente, "vigente", null);
        await Leer(cuenta, HttpStatusCode.Forbidden, "error");

        manager.Error = new InvalidOperationException("Detalle interno de prueba.");
        using var error = await Enviar(cliente, "vigente", null);
        Assert.Equal("No fue posible completar la operación de configuración.",
            (await Leer(error, HttpStatusCode.OK, "error")).GetProperty("message").GetString());
    }

    private static WebApplicationFactory<Program> Factory(ConfiguracionPrueba manager) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Pruebas");
            builder.UseSetting("BaseDatos", "ConfiguracionSinSql");
            builder.UseSetting("ConnectionStrings:ConfiguracionSinSql", "");
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IConfiguracionPagoManager>();
                services.AddSingleton<IConfiguracionPagoManager>(manager);
            });
        });

    private static HttpClient Cliente(WebApplicationFactory<Program> factory) =>
        factory.CreateClient(new() { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });

    private static async Task<HttpResponseMessage> Enviar(HttpClient cliente, string ruta, string? json,
        string? rol = "3", string? cuenta = "12")
    {
        using var solicitud = new HttpRequestMessage(ruta == "vigente" ? HttpMethod.Get : HttpMethod.Put, Ruta + ruta);
        if (rol is not null) solicitud.Headers.Add("X-Rol-Id", rol);
        if (cuenta is not null) solicitud.Headers.Add("X-Cuenta-Id", cuenta);
        if (json is not null) solicitud.Content = new StringContent(json, Encoding.UTF8, "application/json");
        return await cliente.SendAsync(solicitud);
    }

    private static async Task<JsonElement> Leer(HttpResponseMessage respuesta, HttpStatusCode estado, string resultado)
    {
        Assert.Equal(estado, respuesta.StatusCode);
        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(resultado, cuerpo.GetProperty("result").GetString());
        Assert.False(string.IsNullOrWhiteSpace(cuerpo.GetProperty("message").GetString()));
        return cuerpo;
    }

    private sealed class ConfiguracionPrueba : IConfiguracionPagoManager
    {
        public int Cuenta { get; private set; }
        public string? Operacion { get; private set; }
        public Exception? Error { get; set; }

        public ConfiguracionPago ObtenerVigente(int cuenta) => Responder(cuenta, "vigente");

        public ConfiguracionPago GuardarTarifa(int cuenta, GuardarTarifaRequest solicitud)
        {
            Assert.Equal(7, solicitud.IdConfiguracionEsperada);
            Assert.Equal(100.1234m, solicitud.TarifaPorHectarea);
            return Responder(cuenta, "tarifa");
        }

        public ConfiguracionPago GuardarBonificaciones(int cuenta, GuardarBonificacionesRequest solicitud)
        {
            Assert.Equal(7, solicitud.IdConfiguracionEsperada);
            Assert.Equal(8m, solicitud.TopeBonificacionPct);
            return Responder(cuenta, "bonificaciones");
        }

        private ConfiguracionPago Responder(int cuenta, string operacion)
        {
            Cuenta = cuenta;
            Operacion = operacion;
            if (Error is not null) throw Error;
            return new ConfiguracionPago { Id = 8 };
        }
    }
}
