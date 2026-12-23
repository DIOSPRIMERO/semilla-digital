using AppLogic;

namespace API.Services;

public sealed class PagosMensualesService(IPagoMensualManager pagos, TimeProvider reloj,
    IConfiguration configuracion, ILogger<PagosMensualesService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!configuracion.GetValue<bool>("PagosMensuales:Habilitado")) return;
        var cuenta = configuracion.GetValue<int>("PagosMensuales:IdCuentaAdministrador");
        if (cuenta <= 0)
        {
            logger.LogError("La generación mensual requiere PagosMensuales:IdCuentaAdministrador.");
            return;
        }
        // Evita bloquear el arranque del API mientras SQL registra los pagos pendientes.
        await Task.Yield();
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var resultado = pagos.Generar(cuenta, stoppingToken);
                logger.LogInformation("Mensualidad {Periodo}: {Creados} pagos nuevos, {Fallos} planes con error.",
                    resultado.Periodo, resultado.Pagos.Count(p => p.Creado), resultado.Fallos.Count);
                foreach (var fallo in resultado.Fallos)
                    logger.LogWarning("Mensualidad del plan {Plan}: código {Codigo}. {Mensaje}",
                        fallo.IdPlan, fallo.Codigo, fallo.Mensaje);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }
            catch (Exception ex) { logger.LogError(ex, "No se pudo completar la generación mensual; se reintentará."); }
            try { await Task.Delay(CalendarioPagoMensual.Espera(reloj.GetUtcNow()), reloj, stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }
        }
    }
}
