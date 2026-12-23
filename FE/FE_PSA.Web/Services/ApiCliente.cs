using System.Net;
using FE_PSA.Web.Models;

namespace FE_PSA.Web.Services
{
    // llamadas al API desde el servidor con el HttpClient "Api"
    // RolApiHandler agrega el token de la sesión, así el navegador nunca lo ve ni lo puede cambiar
    public class ApiCliente
    {
        public const string MensajeSinConexion = "No se pudo conectar con el servidor. Intente de nuevo.";
        public const string MensajeSesionVencida = "Su sesión venció. Cierre sesión y vuelva a ingresar.";

        private readonly IHttpClientFactory _httpClientFactory;

        public ApiCliente(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        public Task<ApiRespuesta<T>> GetAsync<T>(string url)
            => EnviarAsync<T>(cliente => cliente.GetAsync(url));

        public Task<ApiRespuesta<T>> PostAsync<T>(string url, object? cuerpo = null)
            => EnviarAsync<T>(cliente => cliente.PostAsJsonAsync(url, cuerpo ?? new { }));

        public Task<ApiRespuesta<T>> PutAsync<T>(string url, object cuerpo)
            => EnviarAsync<T>(cliente => cliente.PutAsJsonAsync(url, cuerpo));

        private async Task<ApiRespuesta<T>> EnviarAsync<T>(Func<HttpClient, Task<HttpResponseMessage>> solicitud)
        {
            try
            {
                var cliente = _httpClientFactory.CreateClient("Api");
                using var respuesta = await solicitud(cliente);

                if (respuesta.StatusCode == HttpStatusCode.Unauthorized)
                    return ApiRespuesta<T>.Error(MensajeSesionVencida);

                // RequireRole y las reglas de permisos responden 403 con { message }
                if (respuesta.StatusCode == HttpStatusCode.Forbidden)
                {
                    var error = await respuesta.Content.ReadFromJsonAsync<ApiError>();
                    return ApiRespuesta<T>.Error(error?.Message ?? "No tiene permisos para esta acción.");
                }

                if (!respuesta.IsSuccessStatusCode)
                    return ApiRespuesta<T>.Error(MensajeSinConexion);

                return await respuesta.Content.ReadFromJsonAsync<ApiRespuesta<T>>()
                       ?? ApiRespuesta<T>.Error(MensajeSinConexion);
            }
            catch (HttpRequestException)
            {
                return ApiRespuesta<T>.Error(MensajeSinConexion);
            }
            catch (TaskCanceledException)
            {
                return ApiRespuesta<T>.Error(MensajeSinConexion);
            }
        }
    }
}
