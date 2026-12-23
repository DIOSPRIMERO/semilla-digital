using API.Services;
using DTO;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    // lo que repiten los controladores: leer la cuenta de la sesión y armar la respuesta
    public abstract class ControladorBase : ControllerBase
    {
        // la cuenta la pone IdentidadTokenMiddleware a partir del token
        protected int ObtenerIdCuenta()
        {
            if (!Request.Headers.TryGetValue("X-Cuenta-Id", out var encabezado) ||
                !int.TryParse(encabezado.FirstOrDefault(), out var idCuenta) || idCuenta <= 0)
                throw new ArgumentException("Inicie sesión para continuar.");
            return idCuenta;
        }

        // los ArgumentException llevan mensajes para el usuario; cualquier otro error solo se registra
        protected ApiResponse Ejecutar(Func<object?> operacion, string mensaje = "")
        {
            try
            {
                return new ApiResponse { Result = "ok", Data = operacion(), Message = mensaje };
            }
            catch (ArgumentException ex)
            {
                return new ApiResponse { Result = "error", Message = MensajeError.Para(ex) };
            }
            catch (Exception ex)
            {
                HttpContext.RequestServices.GetRequiredService<ILoggerFactory>()
                    .CreateLogger(GetType()).LogError(ex, "Error en {Ruta}.", Request.Path);
                return new ApiResponse { Result = "error", Message = "No fue posible completar la operación. Intente de nuevo." };
            }
        }
    }
}
