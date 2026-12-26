using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AppLogic;
using static Pruebas.Integracion.ConfiguracionPruebas;

namespace Pruebas.Integracion.Seguridad
{
    // inicio de sesión con una cuenta de cada rol
    public class LoginPorRolPruebas
    {
        [TheoryBaseDatos]
        [InlineData(CorreoPropietario, 1)]
        [InlineData(CorreoIngeniero, 2)]
        [InlineData(CorreoAdministrador, 3)]
        public async Task Login_DevuelveElRolDeLaCuenta(string correo, int rolEsperado)
        {
            using var api = new ApiConBase();
            var respuesta = await IniciarSesion(api, correo, Clave);

            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
            var cuenta = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(rolEsperado, cuenta.GetProperty("rolId").GetInt32());
            Assert.Equal(correo, cuenta.GetProperty("email").GetString());
        }

        [TheoryBaseDatos]
        [InlineData(CorreoAdministrador, "ClaveIncorrecta123")]
        [InlineData("no.existe@example.com", Clave)]
        public async Task Login_ConDatosIncorrectos_Devuelve401(string correo, string clave)
        {
            using var api = new ApiConBase();
            var respuesta = await IniciarSesion(api, correo, clave);
            Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
        }

        [FactBaseDatos]
        public async Task Login_ConVariosFallos_BloqueaAunqueLaClaveSeaCorrecta()
        {
            using var api = new ApiConBase();
            for (int i = 0; i < ControlIntentos.MaximoFallos; i++)
                Assert.Equal(HttpStatusCode.Unauthorized, (await IniciarSesion(api, CorreoPropietario, "Incorrecta1")).StatusCode);

            var respuesta = await IniciarSesion(api, CorreoPropietario, Clave);
            Assert.Equal(HttpStatusCode.TooManyRequests, respuesta.StatusCode);
        }

        // el rol del token es el que abre o cierra cada pantalla
        [TheoryBaseDatos]
        [InlineData(CorreoPropietario, HttpStatusCode.Forbidden)]
        [InlineData(CorreoIngeniero, HttpStatusCode.Forbidden)]
        [InlineData(CorreoAdministrador, HttpStatusCode.OK)]
        public async Task SoloElAdministradorVeLosPermisos(string correo, HttpStatusCode esperado)
        {
            using var api = new ApiConBase();
            using var cliente = await api.Sesion(correo);
            var respuesta = await cliente.GetAsync("/api/Rol/Permisos");
            Assert.Equal(esperado, respuesta.StatusCode);
        }

        private static Task<HttpResponseMessage> IniciarSesion(ApiConBase api, string correo, string clave)
            => api.Cliente().PostAsJsonAsync("/api/Usuario/login", new { email = correo, password = clave });
    }
}
