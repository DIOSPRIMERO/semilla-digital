using DataAccess.Crud;
using DTO;

namespace AppLogic;

public interface IConfiguracionPagoManager
{
    ConfiguracionPago ObtenerVigente(int cuenta);
    ConfiguracionPago GuardarTarifa(int cuenta, GuardarTarifaRequest solicitud);
    ConfiguracionPago GuardarBonificaciones(int cuenta, GuardarBonificacionesRequest solicitud);
}

public sealed class ConfiguracionPagoManager : IConfiguracionPagoManager
{
    private readonly ConfiguracionPagoCrud _crud = new();

    public ConfiguracionPago ObtenerVigente(int cuenta) =>
        ErroresConfiguracionPago.Ejecutar(() => _crud.ObtenerVigente(cuenta));

    public ConfiguracionPago GuardarTarifa(int cuenta, GuardarTarifaRequest solicitud)
    {
        ValidarTarifa(solicitud);
        return ErroresConfiguracionPago.Ejecutar(() => _crud.GuardarTarifa(cuenta, solicitud));
    }

    public ConfiguracionPago GuardarBonificaciones(int cuenta, GuardarBonificacionesRequest solicitud)
    {
        ValidarBonificaciones(solicitud);
        return ErroresConfiguracionPago.Ejecutar(() => _crud.GuardarBonificaciones(cuenta, solicitud));
    }

    public static void ValidarTarifa(GuardarTarifaRequest solicitud)
    {
        ValidarVersion(solicitud.IdConfiguracionEsperada);
        if (solicitud.TarifaPorHectarea is not decimal tarifa || tarifa <= 0m ||
            tarifa > 999999999999999.9999m || decimal.Round(tarifa, 4) != tarifa)
            throw new ArgumentException("La tarifa debe ser positiva y caber en DECIMAL(19,4).");
    }

    public static void ValidarBonificaciones(GuardarBonificacionesRequest solicitud)
    {
        ValidarVersion(solicitud.IdConfiguracionEsperada);
        ValidarPorcentaje(solicitud.BonificacionBosquePrimarioPct, "La bonificación por bosque primario");
        ValidarPorcentaje(solicitud.BonificacionBosqueSecundarioPct, "La bonificación por bosque secundario");
        ValidarPorcentaje(solicitud.BonificacionPlantacionPct, "La bonificación por plantación");
        ValidarPorcentaje(solicitud.BonificacionRiosQuebradasPct, "La bonificación por ríos o quebradas");
        ValidarPorcentaje(solicitud.BonificacionPorNacientePct, "La bonificación por naciente");
        ValidarPorcentaje(solicitud.BonificacionPendienteInclinadaPct, "La bonificación por pendiente inclinada");
        ValidarPorcentaje(solicitud.BonificacionPendienteMuyInclinadaPct, "La bonificación por pendiente muy inclinada");
        ValidarPorcentaje(solicitud.TopeBonificacionPct, "El tope de bonificación");
    }

    private static void ValidarPorcentaje(decimal? porcentaje, string campo)
    {
        if (porcentaje is not decimal valor || valor < 0m || valor > 100m || decimal.Round(valor, 4) != valor)
            throw new ArgumentException($"{campo} debe indicarse entre 0 y 100 % con hasta cuatro decimales.");
    }

    private static void ValidarVersion(int version)
    {
        if (version <= 0) throw new ArgumentException("Indique la configuración consultada previamente.");
    }
}
