using System.Net;
using System.Net.Http.Headers;
using API.Seguridad;
using DTO;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Pruebas.Integracion.Seguridad
{
    // el rol sale del token firmado: los encabezados que mande el cliente no cuentan
    public class TokenAccesoPruebas
    {
        private const string RutaAdministrador = "/api/Rol/Permisos";

        private static WebApplicationFactory<Program> Crear() =>
            new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
            {
                b.UseEnvironment("Pruebas");
                b.UseSetting("Seguridad:PermitirEncabezados", "false");
            });

        private static HttpRequestMessage Solicitud(string? token, string? rolFalso = null)
        {
            var solicitud = new HttpRequestMessage(HttpMethod.Get, RutaAdministrador);
            if (token is not null) solicitud.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            if (rolFalso is not null) solicitud.Headers.Add("X-Rol-Id", rolFalso);
            return solicitud;
        }

        private static async Task<HttpStatusCode> Enviar(WebApplicationFactory<Program> api, HttpRequestMessage solicitud)
        {
            using var cliente = api.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
            using var respuesta = await cliente.SendAsync(solicitud);
            return respuesta.StatusCode;
        }

        [Fact]
        public async Task EncabezadoDeRolSinToken_NoDaAcceso()
        {
            using var api = Crear();
            Assert.Equal(HttpStatusCode.Unauthorized, await Enviar(api, Solicitud(null, "3")));
        }

        [Fact]
        public async Task PropietarioNoPuedeHacersePasarPorAdministrador()
        {
            using var api = Crear();
            var token = api.Services.GetRequiredService<TokenAcceso>().Generar(new CuentaAcceso { Id = 5, IdRol = 1 });
            Assert.Equal(HttpStatusCode.Forbidden, await Enviar(api, Solicitud(token, "3")));
        }

        [Fact]
        public async Task TokenDeAdministrador_DaAcceso()
        {
            using var api = Crear();
            var token = api.Services.GetRequiredService<TokenAcceso>().Generar(new CuentaAcceso { Id = 1, IdRol = 3 });
            Assert.Equal(HttpStatusCode.OK, await Enviar(api, Solicitud(token)));
        }

        [Fact]
        public async Task TokenAlterado_NoDaAcceso()
        {
            using var api = Crear();
            var token = api.Services.GetRequiredService<TokenAcceso>().Generar(new CuentaAcceso { Id = 1, IdRol = 3 });
            var partes = token.Split('.');
            var alterado = $"{partes[0]}.{partes[1]}.{new string('A', partes[2].Length)}";
            Assert.Equal(HttpStatusCode.Unauthorized, await Enviar(api, Solicitud(alterado)));
        }
    }
}
