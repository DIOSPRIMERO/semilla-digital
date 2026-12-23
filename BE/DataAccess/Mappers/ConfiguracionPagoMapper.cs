using DataAccess.Dao;
using DataAccess.Mappers.Interfaces;
using DTO;

namespace DataAccess.Mappers;

internal sealed class ConfiguracionPagoMapper : IObjectMapper
{
    public SqlOperation ObtenerVigente(int cuenta) => ConCuenta("dbo.SP_OBTENER_CONFIGURACION_PAGO_VIGENTE", cuenta);

    public SqlOperation GuardarTarifa(int cuenta, GuardarTarifaRequest solicitud)
    {
        var operacion = ConCuenta("dbo.SP_GUARDAR_TARIFA_POR_HECTAREA", cuenta);
        operacion.AddIntParam("IdConfiguracionEsperada", solicitud.IdConfiguracionEsperada);
        operacion.AddDecimalParam("TarifaPorHectarea", solicitud.TarifaPorHectarea!.Value, 19, 4);
        return operacion;
    }

    public SqlOperation GuardarBonificaciones(int cuenta, GuardarBonificacionesRequest solicitud)
    {
        var operacion = ConCuenta("dbo.SP_GUARDAR_BONIFICACIONES", cuenta);
        operacion.AddIntParam("IdConfiguracionEsperada", solicitud.IdConfiguracionEsperada);
        operacion.AddDecimalParam("BonificacionBosquePrimarioPct", solicitud.BonificacionBosquePrimarioPct!.Value, 7, 4);
        operacion.AddDecimalParam("BonificacionBosqueSecundarioPct", solicitud.BonificacionBosqueSecundarioPct!.Value, 7, 4);
        operacion.AddDecimalParam("BonificacionPlantacionPct", solicitud.BonificacionPlantacionPct!.Value, 7, 4);
        operacion.AddDecimalParam("BonificacionRiosQuebradasPct", solicitud.BonificacionRiosQuebradasPct!.Value, 7, 4);
        operacion.AddDecimalParam("BonificacionPorNacientePct", solicitud.BonificacionPorNacientePct!.Value, 7, 4);
        operacion.AddDecimalParam("BonificacionPendienteInclinadaPct", solicitud.BonificacionPendienteInclinadaPct!.Value, 7, 4);
        operacion.AddDecimalParam("BonificacionPendienteMuyInclinadaPct", solicitud.BonificacionPendienteMuyInclinadaPct!.Value, 7, 4);
        operacion.AddDecimalParam("TopeBonificacionPct", solicitud.TopeBonificacionPct!.Value, 7, 4);
        return operacion;
    }

    public SqlOperation ObtenerHistorial(int cuenta)
    {
        var operacion = new SqlOperation { ProcedureName = "dbo.SP_OBTENER_HISTORIAL_CONFIGURACION" };
        operacion.AddIntParam("IdCuentaAcceso", cuenta);
        return operacion;
    }

    public SqlOperation ObtenerParaSimulador() => new() { ProcedureName = "dbo.SP_OBTENER_CONFIGURACION_SIMULADOR" };

    public BaseClass BuildObject(Dictionary<string, object> fila) => new ConfiguracionPago
    {
        Id = (int)fila["Id"],
        IdCuentaAdministrador = (int)fila["IdCuentaAdministrador"],
        TarifaPorHectarea = (decimal)fila["TarifaPorHectarea"],
        BonificacionBosquePrimarioPct = (decimal)fila["BonificacionBosquePrimarioPct"],
        BonificacionBosqueSecundarioPct = (decimal)fila["BonificacionBosqueSecundarioPct"],
        BonificacionPlantacionPct = (decimal)fila["BonificacionPlantacionPct"],
        BonificacionRiosQuebradasPct = (decimal)fila["BonificacionRiosQuebradasPct"],
        BonificacionPorNacientePct = (decimal)fila["BonificacionPorNacientePct"],
        BonificacionPendienteInclinadaPct = (decimal)fila["BonificacionPendienteInclinadaPct"],
        BonificacionPendienteMuyInclinadaPct = (decimal)fila["BonificacionPendienteMuyInclinadaPct"],
        TopeBonificacionPct = (decimal)fila["TopeBonificacionPct"],
        DeduccionPlataformaPct = (decimal)fila["DeduccionPlataformaPct"],
        DeduccionIngenieroPct = (decimal)fila["DeduccionIngenieroPct"],
        VigenciaDesde = FechaUtc(fila["VigenciaDesde"]),
        VigenciaHasta = fila["VigenciaHasta"] is DBNull ? null : FechaUtc(fila["VigenciaHasta"]),
        FechaCreacion = FechaUtc(fila["FechaCreacion"])
    };

    public List<BaseClass> BuildObjects(List<Dictionary<string, object>> filas) =>
        filas.Select(BuildObject).ToList();

    private static DateTime FechaUtc(object fecha) => DateTime.SpecifyKind((DateTime)fecha, DateTimeKind.Utc);

    private static SqlOperation ConCuenta(string procedimiento, int cuenta)
    {
        var operacion = new SqlOperation { ProcedureName = procedimiento };
        operacion.AddIntParam("IdCuentaAdministrador", cuenta);
        return operacion;
    }
}
