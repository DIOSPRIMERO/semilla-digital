using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AppLogic;
using DTO;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Pruebas.Integracion.Fincas;

// El manager se sustituye: estas pruebas no ejecutan operaciones en SQL.
public class Declaracion6061ContratoPruebas
{
    [Theory]
    [InlineData("GET", "/api/Finca/12/declaraciones", null, null, 401, null)]
    [InlineData("GET", "/api/Finca/12/declaraciones", "2", "7", 403, null)]
    [InlineData("GET", "/api/Finca/12/declaraciones", "1", null, 200, "error")]
    [InlineData("GET", "/api/Finca/12/declaraciones", "1", "7", 200, "ok")]
    [InlineData("POST", "/api/Finca/EnviarDeclaracion", "1", "7", 200, "ok")]
    public async Task RespetaElContrato(
        string metodo, string ruta, string? rol, string? cuenta, int codigo, string? resultado)
    {
        var manager = new Manager();
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IDeclaracionManager>();
                services.AddSingleton<IDeclaracionManager>(manager);
            }));
        using var cliente = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
        using var solicitud = new HttpRequestMessage(new HttpMethod(metodo), ruta);
        if (rol is not null) solicitud.Headers.Add("X-Rol-Id", rol);
        if (cuenta is not null) solicitud.Headers.Add("X-Cuenta-Id", cuenta);
        // El cuerpo no debe poder sustituir la identidad indicada por el encabezado.
        if (metodo == "POST") solicitud.Content = JsonContent.Create(new { idCuentaDueno = 99 });

        using var respuesta = await cliente.SendAsync(solicitud);
        Assert.Equal((HttpStatusCode)codigo, respuesta.StatusCode);
        Assert.Equal(resultado == "ok" ? 1 : 0, manager.Llamadas);
        if (resultado is null) return;

        var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(resultado, json.GetProperty("result").GetString());
        Assert.False(string.IsNullOrWhiteSpace(json.GetProperty("message").GetString()));
        Assert.True(json.TryGetProperty("data", out var datos));
        if (resultado != "ok") return;

        if (metodo == "GET")
        {
            var declaracion = Assert.Single(datos.EnumerateArray());
            Assert.Equal(19, declaracion.GetProperty("id").GetInt32());
            Assert.Equal(12, declaracion.GetProperty("idPropiedad").GetInt32());
            Assert.Equal(1, declaracion.GetProperty("numeroEnvio").GetInt32());
        }
        else
        {
            Assert.Equal(19, datos.GetProperty("idDeclaracion").GetInt32());
            Assert.Equal(12, datos.GetProperty("idPropiedad").GetInt32());
            Assert.Equal("PendienteEvaluacion", datos.GetProperty("estado").GetString());
        }
    }

    [Fact]
    public async Task EnviarDeclaracion_ConIdPropiedad_ReutilizaElContratoDeReenvio()
    {
        var manager = new Manager();
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IDeclaracionManager>();
                services.AddSingleton<IDeclaracionManager>(manager);
            }));
        using var cliente = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
        cliente.DefaultRequestHeaders.Add("X-Rol-Id", "1");
        cliente.DefaultRequestHeaders.Add("X-Cuenta-Id", "7");

        using var respuesta = await cliente.PostAsJsonAsync("/api/Finca/EnviarDeclaracion", new { idPropiedad = 12 });

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal(1, manager.Llamadas);
        Assert.Equal(12, manager.PropiedadRecibida);
        var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("ok", json.GetProperty("result").GetString());
        Assert.Equal(2, json.GetProperty("data").GetProperty("numeroEnvio").GetInt32());
        Assert.Contains("reenvió", json.GetProperty("message").GetString());
    }

    [Fact]
    public async Task EnviarDeclaracion_ConNombre_ConservaDatoYRespuesta()
    {
        var manager = new Manager();
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IDeclaracionManager>();
                services.AddSingleton<IDeclaracionManager>(manager);
            }));
        using var cliente = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
        cliente.DefaultRequestHeaders.Add("X-Rol-Id", "1");
        cliente.DefaultRequestHeaders.Add("X-Cuenta-Id", "7");

        using var respuesta = await cliente.PostAsJsonAsync("/api/Finca/EnviarDeclaracion",
            new { nombre = "Finca Los Pinos" });

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal("Finca Los Pinos", manager.NombreRecibido);
        var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Finca Los Pinos", json.GetProperty("data").GetProperty("nombre").GetString());
    }

    private sealed class Manager : IDeclaracionManager
    {
        public int Llamadas { get; private set; }
        public int? PropiedadRecibida { get; private set; }
        public string? NombreRecibido { get; private set; }

        public ResultadoDeclaracion EnviarDeclaracion(DeclaracionPropiedad datos)
        {
            Llamadas++;
            Assert.Equal(7, datos.IdCuentaDueno);
            PropiedadRecibida = datos.IdPropiedad;
            NombreRecibido = datos.Nombre;
            return new() { Id = 19, IdPropiedad = 12, Nombre = datos.Nombre, Estado = "PendienteEvaluacion", NumeroEnvio = datos.IdPropiedad.HasValue ? 2 : 1 };
        }

        public List<DeclaracionGuardada> ObtenerDeclaraciones(int idCuentaDueno, int idPropiedad)
        {
            Llamadas++;
            Assert.Equal(7, idCuentaDueno);
            Assert.Equal(12, idPropiedad);
            return [new() { Id = 19, IdPropiedad = 12, NumeroEnvio = 1 }];
        }

        // estas pruebas no consultan las fincas del dueño ni su resultado; existen para cumplir la interfaz
        public List<PropiedadDueno> ListarPropiedadesDueno(int idCuentaDueno) => [];

        public ResultadoEvaluacionDueno? ObtenerResultadoEvaluacion(int idCuentaDueno, int idPropiedad) => null;
    }
}
