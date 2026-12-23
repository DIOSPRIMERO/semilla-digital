using System.Net.Http.Headers;

namespace FE_PSA.Web.Services
{
    // agrega a cada llamada el token que entregó el API al iniciar sesión
    // el token va cifrado dentro de la cookie; de él saca el API la cuenta y el rol
    public class RolApiHandler : DelegatingHandler
    {
        public const string ClaimToken = "TokenApi";

        private readonly IHttpContextAccessor _httpContextAccessor;

        public RolApiHandler(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var token = _httpContextAccessor.HttpContext?.User.FindFirst(ClaimToken)?.Value;
            if (!string.IsNullOrEmpty(token))
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            return base.SendAsync(request, cancellationToken);
        }
    }
}
