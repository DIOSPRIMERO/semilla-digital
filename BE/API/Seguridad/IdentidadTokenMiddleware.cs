namespace API.Seguridad
{
    // los controladores leen la cuenta y el rol de X-Cuenta-Id y X-Rol-Id
    // este middleware descarta los que manda el cliente y pone los del token, así nadie puede elegir su rol
    public class IdentidadTokenMiddleware
    {
        private const string EncabezadoRol = "X-Rol-Id";
        private const string EncabezadoCuenta = "X-Cuenta-Id";
        private const string Esquema = "Bearer ";

        private readonly RequestDelegate _siguiente;
        private readonly TokenAcceso _tokens;
        private readonly bool _permitirEncabezados;

        public IdentidadTokenMiddleware(RequestDelegate siguiente, TokenAcceso tokens,
            IConfiguration configuracion, IWebHostEnvironment entorno)
        {
            _siguiente = siguiente;
            _tokens = tokens;
            // solo para las pruebas automáticas; en producción se ignora
            _permitirEncabezados = TokenAcceso.EsLocal(entorno)
                && configuracion.GetValue("Seguridad:PermitirEncabezados", false);
        }

        public Task InvokeAsync(HttpContext contexto)
        {
            var encabezados = contexto.Request.Headers;
            var autorizacion = encabezados.Authorization.ToString();
            var conToken = autorizacion.StartsWith(Esquema, StringComparison.OrdinalIgnoreCase);

            if (conToken || !_permitirEncabezados)
            {
                encabezados.Remove(EncabezadoRol);
                encabezados.Remove(EncabezadoCuenta);
            }

            if (conToken && _tokens.Validar(autorizacion[Esquema.Length..].Trim()) is { } identidad)
            {
                encabezados[EncabezadoRol] = identidad.IdRol;
                encabezados[EncabezadoCuenta] = identidad.IdCuenta;
            }

            return _siguiente(contexto);
        }
    }
}
