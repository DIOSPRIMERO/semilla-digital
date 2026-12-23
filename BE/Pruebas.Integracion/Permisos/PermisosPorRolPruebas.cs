using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Pruebas.Integracion.Permisos
{
    // solo revisa permisos, no usa la base de datos
    public class PermisosPorRolPruebas : IClassFixture<WebApplicationFactory<Program>>
    {
        private readonly HttpClient _cliente;

        public PermisosPorRolPruebas(WebApplicationFactory<Program> fabrica)
        {
            _cliente = fabrica.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        }

        [Fact]
        public async Task Configuracion_SinEncabezadoDeRol_Devuelve401()
        {
            var respuesta = await _cliente.GetAsync("/api/Rol/Permisos");

            Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
        }

        [Theory]
        [InlineData(1, HttpStatusCode.Forbidden)]   // propietario
        [InlineData(2, HttpStatusCode.Forbidden)]   // ingeniero
        [InlineData(3, HttpStatusCode.OK)]          // administrador
        public async Task Configuracion_SegunElRol_PermiteSoloAlAdministrador(int rol, HttpStatusCode esperado)
        {
            var solicitud = new HttpRequestMessage(HttpMethod.Get, "/api/Rol/Permisos");
            solicitud.Headers.Add("X-Rol-Id", rol.ToString());

            var respuesta = await _cliente.SendAsync(solicitud);

            Assert.Equal(esperado, respuesta.StatusCode);
        }
    }
}
