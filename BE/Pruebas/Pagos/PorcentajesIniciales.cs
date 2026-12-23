using DTO;

namespace Pruebas.Pagos;

// configuración con los valores iniciales que usan los criterios de aceptación de las historias 29 a 33 y 132
internal static class PorcentajesIniciales
{
    public static ConfiguracionPago Crear(decimal tarifa = 50000m, decimal tope = 40m) => new()
    {
        TarifaPorHectarea = tarifa,
        BonificacionBosquePrimarioPct = 30m,
        BonificacionBosqueSecundarioPct = 20m,
        BonificacionPlantacionPct = 10m,
        BonificacionRiosQuebradasPct = 10m,
        BonificacionPorNacientePct = 5m,
        BonificacionPendienteInclinadaPct = 10m,
        BonificacionPendienteMuyInclinadaPct = 20m,
        TopeBonificacionPct = tope,
        DeduccionPlataformaPct = 10m,
        DeduccionIngenieroPct = 5m
    };
}
