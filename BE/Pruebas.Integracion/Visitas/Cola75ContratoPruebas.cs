using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AppLogic;
using DTO;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Pruebas.Integracion.Visitas;

// Contrato de #75 con el FE existente. Estas pruebas siempre corren y no necesitan SQL.
public class Cola75ContratoPruebas
{
    private sealed class AsignacionPrueba : IAsignacionManager
    {
        private readonly Func<int,int,ResultadoAsignacion> _tomar;
        public int Llamadas { get; private set; }
        public AsignacionPrueba(Func<int,int,ResultadoAsignacion> tomar) => _tomar = tomar;
        public ResultadoAsignacion TomarPropiedad(int propiedad,int cuenta)
        { Llamadas++; return _tomar(propiedad,cuenta); }
        public List<PropiedadCola> ObtenerCola(string? provincia,string? canton,string? distrito) => throw new NotSupportedException();
        public ResultadoAsignacion AsignarPropiedad(SolicitudAsignacion solicitud) => throw new NotSupportedException();
        public List<AsignacionIngeniero> ObtenerAsignacionesIngeniero(int cuenta,bool soloActivas) => throw new NotSupportedException();
        public ResultadoAsignacion ResponderAsignacion(RespuestaAsignacion respuesta) => throw new NotSupportedException();
        public ResultadoAsignacion ReasignarPropiedad(SolicitudReasignacion solicitud) => throw new NotSupportedException();
        public List<AsignacionActiva> ObtenerAsignacionesActivas() => throw new NotSupportedException();
        public List<IngenieroActivo> ObtenerIngenierosActivos() => throw new NotSupportedException();
    }

    private static WebApplicationFactory<Program> Factory(AsignacionPrueba manager)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName,"API","API.csproj"))) dir = dir.Parent;
        if (dir is null) throw new InvalidOperationException("No se encontro el proyecto API.");
        return new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseContentRoot(Path.Combine(dir.FullName,"API"));
            b.ConfigureTestServices(s =>
            {
                s.RemoveAll<IAsignacionManager>();
                s.AddSingleton<IAsignacionManager>(manager);
            });
        });
    }
    private static HttpClient Client(WebApplicationFactory<Program> factory) => factory.CreateClient(new()
    { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
    private static async Task<HttpResponseMessage> Tomar(HttpClient client,string? rol="2",string? cuenta="11")
    {
        using var request = new HttpRequestMessage(HttpMethod.Post,"/api/Cola/20/Tomar");
        if (rol is not null) request.Headers.Add("X-Rol-Id",rol);
        if (cuenta is not null) request.Headers.Add("X-Cuenta-Id",cuenta);
        return await client.SendAsync(request);
    }
    private static async Task<JsonElement> Error(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK,response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("error",body.GetProperty("result").GetString());
        Assert.False(string.IsNullOrWhiteSpace(body.GetProperty("message").GetString()));
        Assert.True(body.TryGetProperty("data",out _));
        return body;
    }

    [Fact]
    public async Task Exito_DevuelveApiResponseConAsignacionYEstado()
    {
        var manager = new AsignacionPrueba((propiedad,cuenta) =>
        {
            Assert.Equal(20,propiedad); Assert.Equal(11,cuenta);
            return new ResultadoAsignacion { Id=42,IdPropiedad=propiedad,Estado="Aceptada",EstadoPropiedad="Asignada" };
        });
        using var factory = Factory(manager); using var client = Client(factory);
        using var response = await Tomar(client);
        Assert.Equal(HttpStatusCode.OK,response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("ok",body.GetProperty("result").GetString());
        Assert.Equal(42,body.GetProperty("data").GetProperty("idAsignacion").GetInt32());
        Assert.Equal("Asignada",body.GetProperty("data").GetProperty("estadoPropiedad").GetString());
        Assert.Equal(1,manager.Llamadas);
    }

    [Theory]
    [InlineData(51703)]
    [InlineData(51704)]
    [InlineData(51705)]
    [InlineData(51714)]
    public async Task ErrorDeNegocio_ConservaMensajeYCodigo_ConHttp200(int codigo)
    {
        const string mensaje = "La finca ya no esta disponible para esta operacion.";
        var manager = new AsignacionPrueba((_,_) => throw new ColaAsignacionException(codigo,mensaje,new Exception("Prueba")));
        using var factory = Factory(manager); using var client = Client(factory);
        using var response = await Tomar(client); var body = await Error(response);
        Assert.Equal(mensaje,body.GetProperty("message").GetString());
        Assert.Equal(codigo,body.GetProperty("data").GetProperty("codigo").GetInt32());
    }

    [Fact]
    public async Task ArgumentoInvalido_DevuelveMensajeDeErrorConHttp200()
    {
        const string mensaje = "Indique una finca valida.";
        var manager = new AsignacionPrueba((_,_) => throw new ArgumentException(mensaje));
        using var factory = Factory(manager); using var client = Client(factory);
        using var response = await Tomar(client); var body = await Error(response);
        Assert.Equal(mensaje,body.GetProperty("message").GetString());
    }

    [Fact]
    public async Task ErrorInesperado_DevuelveMensajeGenericoSinDetallesInternos()
    {
        var manager = new AsignacionPrueba((_,_) => throw new InvalidOperationException("Detalle interno de prueba"));
        using var factory = Factory(manager); using var client = Client(factory);
        using var response = await Tomar(client); var body = await Error(response);
        Assert.Equal("No fue posible tomar la finca. Intente nuevamente.",body.GetProperty("message").GetString());
        Assert.DoesNotContain("Detalle interno",body.ToString());
    }

    [Theory]
    [InlineData(null,"11",401)]
    [InlineData("1","11",403)]
    [InlineData("2",null,401)]
    [InlineData("2","invalido",401)]
    public async Task FaltaDePermisosOIdentidad_NoEjecutaElGuardado(string? rol,string? cuenta,int estado)
    {
        var manager = new AsignacionPrueba((_,_) => throw new InvalidOperationException("No debe ejecutarse"));
        using var factory = Factory(manager); using var client = Client(factory);
        using var response = await Tomar(client,rol,cuenta);
        Assert.Equal((HttpStatusCode)estado,response.StatusCode);
        Assert.Equal(0,manager.Llamadas);
    }

    [Theory]
    [InlineData(51701)]
    [InlineData(51702)]
    [InlineData(51708)]
    public async Task CuentaRechazadaPorLaBase_Conserva403(int codigo)
    {
        var manager = new AsignacionPrueba((_,_) => throw new ColaAsignacionException(codigo,"Cuenta sin permisos.",new Exception("Prueba")));
        using var factory = Factory(manager); using var client = Client(factory);
        using var response = await Tomar(client);
        Assert.Equal(HttpStatusCode.Forbidden,response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("error",body.GetProperty("result").GetString());
        Assert.Equal(codigo,body.GetProperty("data").GetProperty("codigo").GetInt32());
    }
}
