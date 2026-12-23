using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using API.Services;
using AppLogic;
using DTO;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.Abstractions;

namespace Pruebas.Integracion.Pagos;

public sealed class PagoMensualContratoPruebas
{
    [Theory]
    [InlineData(null, null, 401)]
    [InlineData("1", "9", 403)]
    [InlineData("2", "9", 403)]
    [InlineData("3", null, 401)]
    [InlineData("3", "0", 401)]
    public async Task ExigeAdministradorYCuenta(string? rol, string? cuenta, int codigo)
    {
        var manager = new MensualidadesPrueba();
        using var api = Api(manager);
        using var cliente = api.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        using var solicitud = new HttpRequestMessage(HttpMethod.Post, "/api/Pago/generacion-mensual");
        if (rol is not null) solicitud.Headers.Add("X-Rol-Id", rol);
        if (cuenta is not null) solicitud.Headers.Add("X-Cuenta-Id", cuenta);
        using var respuesta = await cliente.SendAsync(solicitud);
        Assert.Equal(codigo, (int)respuesta.StatusCode);
        Assert.Equal(0, manager.Llamadas);
    }

    [Fact]
    public async Task MantieneApiResponseYUsaLaCuentaDelEncabezado()
    {
        var manager = new MensualidadesPrueba();
        using var api = Api(manager);
        using var cliente = api.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        using var solicitud = new HttpRequestMessage(HttpMethod.Post, "/api/Pago/generacion-mensual");
        solicitud.Headers.Add("X-Rol-Id", "3");
        solicitud.Headers.Add("X-Cuenta-Id", "31");
        using var respuesta = await cliente.SendAsync(solicitud);
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var contenido = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("ok", contenido.GetProperty("result").GetString());
        Assert.Equal("2026-12-01", contenido.GetProperty("data").GetProperty("periodo").GetString());
        Assert.Equal(31, manager.Cuenta);
    }

    [Fact]
    public async Task ProcesoDeshabilitadoNoGeneraPagos()
    {
        var manager = new MensualidadesPrueba();
        using var servicio = Servicio(manager, false, 31);
        await servicio.StartAsync(default);
        await servicio.StopAsync(default);
        Assert.Equal(0, manager.Llamadas);
    }

    [Fact]
    public async Task UnLoteParcialInformaElErrorYConservaLosIdsRegistrados()
    {
        var manager = new MensualidadesPrueba { Respuesta = _ => new(new(2026, 12, 1),
            [new(8, 12, new(2026, 12, 1), true)], [new(9, 53812, "El cálculo no concilia.")]) };
        using var api = Api(manager);
        using var cliente = api.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        using var solicitud = new HttpRequestMessage(HttpMethod.Post, "/api/Pago/generacion-mensual");
        solicitud.Headers.Add("X-Rol-Id", "3");
        solicitud.Headers.Add("X-Cuenta-Id", "31");
        using var respuesta = await cliente.SendAsync(solicitud);
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var contenido = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("error", contenido.GetProperty("result").GetString());
        Assert.Equal(12, contenido.GetProperty("data").GetProperty("pagos")[0].GetProperty("idPago").GetInt32());
        Assert.Equal(53812, contenido.GetProperty("data").GetProperty("fallos")[0].GetProperty("codigo").GetInt32());
    }

    [Fact]
    public async Task ProcesoSinCuentaNoGeneraPagos()
    {
        var manager = new MensualidadesPrueba();
        using var servicio = Servicio(manager, true, 0);
        await servicio.StartAsync(default);
        await servicio.StopAsync(default);
        Assert.Equal(0, manager.Llamadas);
    }

    [Fact]
    public async Task ProcesoHabilitadoRecuperaElMesAlArrancar()
    {
        var manager = new MensualidadesPrueba();
        using var servicio = Servicio(manager, true, 31);
        await servicio.StartAsync(default);
        await manager.Ejecutado.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await servicio.StopAsync(default);
        Assert.Equal(1, manager.Llamadas);
        Assert.Equal(31, manager.Cuenta);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ProgramaElCambioDeMesYReintentaUnFallo(bool fallarPrimera)
    {
        var reloj = new RelojProgramable(DateTimeOffset.Parse("2026-12-01T05:59:59Z"));
        var periodos = new List<DateOnly>();
        var segunda = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var manager = new MensualidadesPrueba
        {
            Respuesta = _ =>
            {
                var periodo = CalendarioPagoMensual.Periodo(reloj.GetUtcNow());
                periodos.Add(periodo);
                if (periodos.Count == 2) segunda.TrySetResult();
                if (fallarPrimera && periodos.Count == 1) throw new InvalidOperationException("Fallo transitorio de prueba");
                return new(periodo, [], []);
            }
        };
        using var servicio = new PagosMensualesService(manager, reloj, Configuracion(true, 31),
            NullLogger<PagosMensualesService>.Instance);
        await servicio.StartAsync(default);
        var temporizador = await reloj.Programado.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(TimeSpan.FromSeconds(1), temporizador.Espera);
        reloj.Avanzar(temporizador);
        await segunda.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await servicio.StopAsync(default);
        Assert.Equal(new[] { new DateOnly(2026, 11, 1), new DateOnly(2026, 12, 1) }, periodos);
        Assert.Equal(2, manager.Llamadas);
    }

    private static PagosMensualesService Servicio(MensualidadesPrueba manager, bool habilitado, int cuenta) => new(
        manager, TimeProvider.System, Configuracion(habilitado, cuenta), NullLogger<PagosMensualesService>.Instance);

    private static IConfiguration Configuracion(bool habilitado, int cuenta) =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["PagosMensuales:Habilitado"] = habilitado.ToString(),
            ["PagosMensuales:IdCuentaAdministrador"] = cuenta.ToString()
        }).Build();

    private static WebApplicationFactory<Program> Api(MensualidadesPrueba manager) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("BaseDatos", "MensualidadSinSql");
            builder.UseSetting("Correo:EnviarReal", "false");
            builder.UseSetting("PagosMensuales:Habilitado", "false");
            builder.ConfigureTestServices(servicios =>
            {
                servicios.RemoveAll<IPagoMensualManager>();
                servicios.AddSingleton<IPagoMensualManager>(manager);
            });
        });

    private sealed class MensualidadesPrueba : IPagoMensualManager
    {
        public Func<int, GeneracionMensual>? Respuesta { get; init; }
        public int Llamadas { get; private set; }
        public int Cuenta { get; private set; }
        public TaskCompletionSource Ejecutado { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public GeneracionMensual Generar(int cuenta, CancellationToken cancelacion = default)
        {
            Llamadas++;
            Cuenta = cuenta;
            Ejecutado.TrySetResult();
            return Respuesta?.Invoke(cuenta) ?? new(new(2026, 12, 1), [new(8, 12, new(2026, 12, 1), true)], []);
        }
    }

    private sealed class RelojProgramable(DateTimeOffset ahora) : TimeProvider
    {
        private readonly object _sincronizacion = new();
        private DateTimeOffset _ahora = ahora;
        public TaskCompletionSource<Temporizador> Programado { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public override DateTimeOffset GetUtcNow() { lock (_sincronizacion) return _ahora; }
        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            var temporizador = new Temporizador(callback, state, dueTime);
            Programado.TrySetResult(temporizador);
            return temporizador;
        }
        public void Avanzar(Temporizador temporizador)
        {
            lock (_sincronizacion) _ahora += temporizador.Espera;
            temporizador.Disparar();
        }
    }

    private sealed class Temporizador(TimerCallback callback, object? estado, TimeSpan espera) : ITimer
    {
        public TimeSpan Espera { get; private set; } = espera;
        public void Disparar() => callback(estado);
        public bool Change(TimeSpan dueTime, TimeSpan period) { Espera = dueTime; return true; }
        public void Dispose() { }
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
