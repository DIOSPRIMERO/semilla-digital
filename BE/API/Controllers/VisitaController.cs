using API.Services;
using API.Attributes;
using AppLogic;
using DTO;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace API.Controllers;

[Route("api/[controller]")]
[ApiController]
[ValidarSolicitudVersionTecnica]
public class VisitaController : ControllerBase
{
    private readonly IDeclaracionVersionTecnicaManager _manager;
    private readonly IEvaluacionManager _evaluacionManager;
    private readonly ILogger<VisitaController> _logger;

    public VisitaController(
        IDeclaracionVersionTecnicaManager manager,
        IEvaluacionManager evaluacionManager,
        ILogger<VisitaController> logger)
    {
        _manager = manager;
        _evaluacionManager = evaluacionManager;
        _logger = logger;
    }

    [HttpPost("evaluacion-tecnica")]
    [RequireRole((int)RolEnum.Ingeniero)]
    public IActionResult RegistrarEvaluacion([FromBody] VersionTecnicaRequest datos)
    {
        return Ejecutar(
            cuenta => _manager.Guardar(cuenta, datos),
            "La versión técnica fue guardada sin modificar la declaración original ni cerrar la visita.");
    }

    [HttpGet("evaluaciones")]
    [RequireRole((int)RolEnum.Administrador, (int)RolEnum.Ingeniero)]
    public IActionResult ListarEvaluaciones([FromQuery] int idPropiedad)
    {
        return Ejecutar(
            cuenta => _manager.Historial(cuenta, idPropiedad),
            "Versiones técnicas consultadas.");
    }

    // Rutas del PR45: resuelven la version guardada, sin crear una segunda evaluacion.
    [HttpPost("RegistrarResolucion")]
    [RequireRole((int)RolEnum.Ingeniero)]
    [ValidarSolicitudVersionTecnica(exigirCuenta: true)]
    public IActionResult RegistrarResolucion([FromBody] ResolucionEvaluacion datos)
    {
        return Ejecutar(cuenta =>
        {
            datos.IdCuentaIngeniero = cuenta;
            var resultado = _evaluacionManager.RegistrarResolucion(datos);
            return new
            {
                idVersionTecnica = resultado.Id,
                idAsignacion = resultado.IdAsignacion,
                idDeclaracion = resultado.IdDeclaracion,
                idPropiedad = resultado.IdPropiedad,
                idCuentaResponsable = resultado.IdCuentaResponsable,
                fechaBorrador = resultado.FechaBorrador,
                fechaDecision = resultado.FechaDecision,
                resultado = resultado.Resultado,
                estadoPropiedad = resultado.EstadoPropiedad,
                tieneDiscrepancias = resultado.TieneDiscrepancias,
                fechaEvaluacion = resultado.FechaEvaluacion,
                calculo = resultado.Calculo
            };
        }, "La resolución fue registrada sobre la versión técnica existente.");
    }

    [HttpGet("ObtenerResolucion/{idAsignacion}")]
    [RequireRole((int)RolEnum.Administrador, (int)RolEnum.Ingeniero)]
    [ValidarSolicitudVersionTecnica(exigirCuenta: true)]
    public IActionResult ObtenerResolucion(int idAsignacion)
    {
        return Ejecutar(cuenta =>
            _evaluacionManager.ObtenerResolucion(idAsignacion, cuenta)
            ?? throw new VersionTecnicaException(51807,
                "Esta visita todavía no tiene una resolución registrada.",
                new InvalidOperationException("La consulta no devolvió una resolución.")),
            "Resolución consultada.");
    }

    private IActionResult Ejecutar(Func<int, object> operacion, string mensaje)
    {
        // los encabezados los pone IdentidadTokenMiddleware con los datos del token
        // SQL valida el rol, el estado y la asignacion de la cuenta indicada.
        if (!ValidarSolicitudVersionTecnicaAttribute.IntentarObtenerCuenta(Request, out var cuenta))
            return Unauthorized(ValidarSolicitudVersionTecnicaAttribute.CuentaRequerida());

        try
        {
            return Ok(new ApiResponse
            {
                Result = "ok",
                Message = mensaje,
                Data = operacion(cuenta)
            });
        }
        catch (VersionTecnicaException ex)
        {
            var respuesta = new ApiResponse
            {
                Result = "error",
                Message = MensajeError.Para(ex),
                Data = new { codigo = ex.Codigo }
            };
            return ex.Codigo is 53701 or 53703 or 51802
                ? StatusCode(403, respuesta)
                : Ok(respuesta);
        }
        catch (ValidationException ex)
        {
            return Ok(new ApiResponse { Result = "error", Message = MensajeError.Para(ex) });
        }
        catch (ArgumentException ex)
        {
            return Ok(new ApiResponse { Result = "error", Message = MensajeError.Para(ex) });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al guardar o consultar una versión técnica.");
            return Ok(new ApiResponse
            {
                Result = "error",
                Message = "No fue posible completar la operación de evaluación técnica. Intente nuevamente."
            });
        }
    }
}
