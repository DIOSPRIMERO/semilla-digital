using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Pruebas.Integracion;

// API completo contra la base de demostración, con sesiones reales (login y token)
public sealed class ApiConBase : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Pruebas");
        builder.UseSetting("BaseDatos", "Demo");
        builder.UseSetting("ConnectionStrings:Demo", ConfiguracionPruebas.Cadena);
        builder.UseSetting("Correo:EnviarReal", "false");
        builder.UseSetting("Seguridad:PermitirEncabezados", "false");
    }

    public HttpClient Cliente() => CreateClient(new() { BaseAddress = new Uri("https://localhost") });

    public async Task<HttpClient> Sesion(string correo)
    {
        var cliente = Cliente();
        using var respuesta = await cliente.PostAsJsonAsync("/api/Usuario/login", new { email = correo, password = ConfiguracionPruebas.Clave });
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var cuenta = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", cuenta.GetProperty("token").GetString());
        return cliente;
    }
}

public static class RespuestasApi
{
    public static async Task<JsonElement> Leer(this HttpClient cliente, string ruta)
        => await Datos(await cliente.GetAsync(ruta));

    public static async Task<JsonElement> Enviar(this HttpClient cliente, string ruta, object? cuerpo = null)
        => await Datos(await cliente.PostAsJsonAsync(ruta, cuerpo ?? new { }));

    // data de una respuesta correcta; si el API respondió con error la prueba muestra su mensaje
    private static async Task<JsonElement> Datos(HttpResponseMessage respuesta)
    {
        using (respuesta)
        {
            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
            var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
            Assert.True(json.GetProperty("result").GetString() == "ok", json.GetProperty("message").GetString());
            return json.GetProperty("data");
        }
    }
}
