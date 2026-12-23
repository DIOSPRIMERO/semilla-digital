using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AppLogic;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Pruebas.Integracion.Pagos;

// permisos y validaciones del plan de pago que no llegan a la base
public sealed class PlanContratoPruebas
{
    [Fact]
    public async Task ActivarExigeAdministradorCuentaYVersion()
    {
        using var api = Api();
        using var cliente = api.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        await Activar(cliente, 1, 1, 1, HttpStatusCode.Forbidden, rol: 1);
        await Activar(cliente, 0, 1, 1, HttpStatusCode.Unauthorized);
        var invalida = await Activar(cliente, 1, 1, 0);
        Assert.Equal("error", invalida.GetProperty("result").GetString());
    }

    [Fact]
    public async Task HistorialExigeRolCuentaYPeriodoValido()
    {
        using var api = Api();
        using var cliente = api.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        using var sinCuenta = new HttpRequestMessage(HttpMethod.Get, "/api/Pago/historial/1");
        sinCuenta.Headers.Add("X-Rol-Id", "1");
        using var respuesta = await cliente.SendAsync(sinCuenta);
        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
        await Historial(cliente, 1, 1, 2, "2027-01-01", HttpStatusCode.Forbidden);
        var invalido = await Historial(cliente, 1, 1, 1, "2027-01-02");
        Assert.Equal("error", invalido.GetProperty("result").GetString());
        Assert.Contains("día 1", invalido.GetProperty("message").GetString());
    }

    [Fact]
    public void HistorialRechazaFiltroFueraDeCalendario()
    {
        var manager = new PlanPagoManager();
        Assert.Throws<ArgumentException>(() => manager.Historial(1, 1, new DateOnly(2026, 12, 2), null));
        Assert.Throws<ArgumentException>(() => manager.Historial(1, 1, new DateOnly(2027, 1, 1), new DateOnly(2026, 12, 1)));
    }

    private static WebApplicationFactory<Program> Api() =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Pruebas");
            builder.UseSetting("BaseDatos", "SinBase");
        });

    private static async Task<JsonElement> Activar(HttpClient cliente, int cuenta, int finca, int version,
        HttpStatusCode estado = HttpStatusCode.OK, int rol = 3)
    {
        using var solicitud = new HttpRequestMessage(HttpMethod.Post, "/api/Pago/generacion-planes");
        solicitud.Headers.Add("X-Rol-Id", rol.ToString());
        if (cuenta > 0) solicitud.Headers.Add("X-Cuenta-Id", cuenta.ToString());
        solicitud.Content = JsonContent.Create(new { idPropiedad = finca, idVersionTecnica = version });
        using var respuesta = await cliente.SendAsync(solicitud);
        Assert.Equal(estado, respuesta.StatusCode);
        return await respuesta.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task<JsonElement> Historial(HttpClient cliente, int finca, int cuenta, int rol, string periodo,
        HttpStatusCode estado = HttpStatusCode.OK)
    {
        using var solicitud = new HttpRequestMessage(HttpMethod.Get,
            $"/api/Pago/historial/{finca}?desde={periodo}&hasta={periodo}");
        solicitud.Headers.Add("X-Rol-Id", rol.ToString());
        solicitud.Headers.Add("X-Cuenta-Id", cuenta.ToString());
        using var respuesta = await cliente.SendAsync(solicitud);
        Assert.Equal(estado, respuesta.StatusCode);
        return await respuesta.Content.ReadFromJsonAsync<JsonElement>();
    }
}
