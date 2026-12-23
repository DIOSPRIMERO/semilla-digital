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

// Mismo grupo no paralelo que los contratos existentes: SqlDao conserva configuracion global.
// Estas pruebas sustituyen el manager y no ejecutan operaciones en SQL.
public class VersionTecnica87ContratoPruebas
{
    private sealed class ManagerPrueba : IDeclaracionVersionTecnicaManager
    {
        public int Guardados { get; private set; }
        public int Consultas { get; private set; }
        public Func<int, VersionTecnicaRequest, VersionTecnicaResultado> AlGuardar { get; set; }
            = (_, r) => new() { Id = 87, IdAsignacion = r.IdAsignacion, Resultado = null };
        public Func<int, int, List<VersionTecnicaResultado>> AlConsultar { get; set; }
            = (_, p) => new() { new() { Id = 87, IdPropiedad = p, Resultado = null } };

        public VersionTecnicaResultado Guardar(int cuenta, VersionTecnicaRequest datos)
        {
            Guardados++;
            return AlGuardar(cuenta, datos);
        }

        public List<VersionTecnicaResultado> Historial(int cuenta, int propiedad)
        {
            Consultas++;
            return AlConsultar(cuenta, propiedad);
        }
    }

    private static WebApplicationFactory<Program> Factory(ManagerPrueba manager)
    {
        var directorio = new DirectoryInfo(AppContext.BaseDirectory);
        while (directorio is not null && !File.Exists(Path.Combine(directorio.FullName, "API", "API.csproj")))
            directorio = directorio.Parent;
        if (directorio is null) throw new InvalidOperationException("No se encontro el proyecto API.");

        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseContentRoot(Path.Combine(directorio.FullName, "API"));
            builder.ConfigureTestServices(servicios =>
            {
                servicios.RemoveAll<IDeclaracionVersionTecnicaManager>();
                servicios.AddSingleton<IDeclaracionVersionTecnicaManager>(manager);
            });
        });
    }

    private static HttpClient Client(WebApplicationFactory<Program> factory)
        => factory.CreateClient(new() { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });

    private static async Task<HttpResponseMessage> Enviar(
        HttpClient cliente, string? rol = "2", string? cuenta = "11",
        string json = "{\"idAsignacion\":20}", bool consultar = false)
    {
        using var solicitud = new HttpRequestMessage(
            consultar ? HttpMethod.Get : HttpMethod.Post,
            consultar ? "/api/Visita/evaluaciones?idPropiedad=30" : "/api/Visita/evaluacion-tecnica");
        if (rol is not null) solicitud.Headers.Add("X-Rol-Id", rol);
        if (cuenta is not null) solicitud.Headers.Add("X-Cuenta-Id", cuenta);
        if (!consultar) solicitud.Content = new StringContent(json, Encoding.UTF8, "application/json");
        return await cliente.SendAsync(solicitud);
    }

    private static async Task<JsonElement> Cuerpo(HttpResponseMessage respuesta, string resultado, HttpStatusCode estado = HttpStatusCode.OK)
    {
        Assert.Equal(estado, respuesta.StatusCode);
        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(resultado, cuerpo.GetProperty("result").GetString());
        Assert.False(string.IsNullOrWhiteSpace(cuerpo.GetProperty("message").GetString()));
        Assert.True(cuerpo.TryGetProperty("data", out _));
        return cuerpo;
    }

    [Fact]
    public async Task GuardarSinDecision_UsaCuentaDelEncabezadoYDevuelveApiResponse()
    {
        var manager = new ManagerPrueba
        {
            AlGuardar = (cuenta, datos) =>
            {
                Assert.Equal(11, cuenta);
                Assert.Equal(20, datos.IdAsignacion);
                Assert.Equal("MuyInclinada", datos.PendienteValidada);
                return new() { Id = 87, IdAsignacion = 20, IdDeclaracion = 25, IdPropiedad = 30, Resultado = null };
            }
        };
        using var factory = Factory(manager);
        using var cliente = Client(factory);
        using var respuesta = await Enviar(cliente, json: "{\"idAsignacion\":20,\"pendienteValidada\":\"MuyInclinada\"}");
        var cuerpo = await Cuerpo(respuesta, "ok");
        var datos = cuerpo.GetProperty("data");
        Assert.Equal(87, datos.GetProperty("id").GetInt32());
        Assert.Equal(25, datos.GetProperty("idDeclaracion").GetInt32());
        Assert.Equal(JsonValueKind.Null, datos.GetProperty("resultado").ValueKind);
        Assert.Equal(1, manager.Guardados);
    }

    [Theory]
    [InlineData("2")]
    [InlineData("3")]
    public async Task Historial_IngenieroYAdministradorRecibenApiResponse(string rol)
    {
        var manager = new ManagerPrueba
        {
            AlConsultar = (cuenta, propiedad) =>
            {
                Assert.Equal(11, cuenta);
                Assert.Equal(30, propiedad);
                return new() { new() { Id = 87, IdPropiedad = propiedad, Resultado = null } };
            }
        };
        using var factory = Factory(manager);
        using var cliente = Client(factory);
        using var respuesta = await Enviar(cliente, rol: rol, consultar: true);
        var cuerpo = await Cuerpo(respuesta, "ok");
        Assert.Equal(87, Assert.Single(cuerpo.GetProperty("data").EnumerateArray()).GetProperty("id").GetInt32());
        Assert.Equal(1, manager.Consultas);
    }

    [Theory]
    [InlineData(null, "11", 401)]
    [InlineData("1", "11", 403)]
    [InlineData("3", "11", 403)]
    [InlineData("2", null, 401)]
    [InlineData("2", "0", 401)]
    [InlineData("2", "-1", 401)]
    [InlineData("2", "invalida", 401)]
    public async Task GuardadoSinPermisos_NoInvocaManager(string? rol, string? cuenta, int estado)
    {
        var manager = new ManagerPrueba();
        using var factory = Factory(manager);
        using var cliente = Client(factory);
        using var respuesta = await Enviar(cliente, rol, cuenta);
        Assert.Equal((HttpStatusCode)estado, respuesta.StatusCode);
        Assert.Equal(0, manager.Guardados);
    }

    [Theory]
    [InlineData(null, 401)]
    [InlineData("1", 403)]
    public async Task HistorialSinPermisos_NoInvocaManager(string? rol, int estado)
    {
        var manager = new ManagerPrueba();
        using var factory = Factory(manager);
        using var cliente = Client(factory);
        using var respuesta = await Enviar(cliente, rol: rol, consultar: true);
        Assert.Equal((HttpStatusCode)estado, respuesta.StatusCode);
        Assert.Equal(0, manager.Consultas);
    }

    [Theory]
    [InlineData("{\"idAsignacion\":0}")]
    [InlineData("{\"idAsignacion\":20,\"pendienteValidada\":\"Montanosa\"}")]
    [InlineData("{\"idAsignacion\":20,\"tipoVegetacionValidada\":\"Inventada\"}")]
    [InlineData("{\"idAsignacion\":20,\"cantidadNacientesValidada\":-1}")]
    [InlineData("{\"idAsignacion\":20,\"resultado\":\"Aprobada\"}")]
    [InlineData("{\"idAsignacion\":20,\"motivoRechazo\":\"No pertenece al guardado\"}")]
    [InlineData("{\"idAsignacion\":20,\"idCuentaIngeniero\":99}")]
    [InlineData("{\"idAsignacion\":")]
    [InlineData("null")]
    public async Task EntradaInvalida_ConservaApiResponseYNoGuarda(string json)
    {
        var manager = new ManagerPrueba();
        using var factory = Factory(manager);
        using var cliente = Client(factory);
        using var respuesta = await Enviar(cliente, json: json);
        await Cuerpo(respuesta, "error");
        Assert.Equal(0, manager.Guardados);
    }

    [Fact]
    public async Task ObservacionesDemasiadoLargas_NoInvocaManager()
    {
        var manager = new ManagerPrueba();
        using var factory = Factory(manager);
        using var cliente = Client(factory);
        var json = JsonSerializer.Serialize(new { idAsignacion = 20, observaciones = new string('x', 2001) });
        using var respuesta = await Enviar(cliente, json: json);
        await Cuerpo(respuesta, "error");
        Assert.Equal(0, manager.Guardados);
    }

    [Theory]
    [InlineData(53702)]
    [InlineData(53704)]
    [InlineData(53705)]
    [InlineData(53706)]
    [InlineData(53707)]
    public async Task ErrorDeNegocio_ConservaMensajeYCodigoConHttp200(int codigo)
    {
        const string mensaje = "La evaluación no permite esta operación.";
        var manager = new ManagerPrueba
        {
            AlGuardar = (_, _) => throw new VersionTecnicaException(codigo, mensaje, new Exception("Interno"))
        };
        using var factory = Factory(manager);
        using var cliente = Client(factory);
        using var respuesta = await Enviar(cliente);
        var cuerpo = await Cuerpo(respuesta, "error");
        Assert.Equal(mensaje, cuerpo.GetProperty("message").GetString());
        Assert.Equal(codigo, cuerpo.GetProperty("data").GetProperty("codigo").GetInt32());
    }

    [Theory]
    [InlineData(53701)]
    [InlineData(53703)]
    public async Task CuentaRechazada_Conserva403YApiResponse(int codigo)
    {
        var manager = new ManagerPrueba
        {
            AlGuardar = (_, _) => throw new VersionTecnicaException(codigo, "No tiene permiso.", new Exception("Interno"))
        };
        using var factory = Factory(manager);
        using var cliente = Client(factory);
        using var respuesta = await Enviar(cliente);
        var cuerpo = await Cuerpo(respuesta, "error", HttpStatusCode.Forbidden);
        Assert.Equal(codigo, cuerpo.GetProperty("data").GetProperty("codigo").GetInt32());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ErrorInesperado_NoExponeDetallesInternos(bool consultar)
    {
        var manager = new ManagerPrueba
        {
            AlGuardar = (_, _) => throw new InvalidOperationException("Detalle interno confidencial"),
            AlConsultar = (_, _) => throw new InvalidOperationException("Detalle interno confidencial")
        };
        using var factory = Factory(manager);
        using var cliente = Client(factory);
        using var respuesta = await Enviar(cliente, consultar: consultar);
        var cuerpo = await Cuerpo(respuesta, "error");
        Assert.DoesNotContain("confidencial", cuerpo.ToString());
        Assert.DoesNotContain("InvalidOperationException", cuerpo.ToString());
    }

    [Fact]
    public void Manager_OtraSinDescripcion_SeRechazaAntesDeAccederASql()
    {
        var manager = new DeclaracionVersionTecnicaManager();
        Assert.Throws<ArgumentException>(() => manager.Guardar(11, new()
        {
            IdAsignacion = 20, TipoVegetacionValidada = "Otra"
        }));
    }

    [Fact]
    public void Manager_TextoEnBlanco_SeRechazaAntesDeAccederASql()
    {
        var manager = new DeclaracionVersionTecnicaManager();
        Assert.Throws<ArgumentException>(() => manager.Guardar(11, new()
        {
            IdAsignacion = 20, UsoSueloValidado = "   "
        }));
    }

    [Fact]
    public void Manager_ValoresFueraDelCatalogo_SeRechazanAntesDeAccederASql()
    {
        var manager = new DeclaracionVersionTecnicaManager();
        Assert.Throws<ValidationException>(() => manager.Guardar(11, new()
        {
            IdAsignacion = 20, PendienteValidada = "Montanosa"
        }));
    }
}
