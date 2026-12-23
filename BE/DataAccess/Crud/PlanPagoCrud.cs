using System.Data;
using System.Text.Json;
using DataAccess.Dao;
using DTO;
using Microsoft.Data.SqlClient;

namespace DataAccess.Crud;

public sealed class PlanPagoCrud
{
    public PlanPagoActivado Activar(int cuenta, int finca, int version)
    {
        var operacion = new SqlOperation { ProcedureName = "dbo.SP_ACTIVAR_PLAN_APROBADO" };
        operacion.AddIntParam("IdCuentaAdministrador", cuenta);
        operacion.AddIntParam("IdPropiedad", finca);
        operacion.AddIntParam("IdVersionTecnica", version);
        var fila = SqlDao.GetInstance().ExecuteStoredProcedureWithQuery(operacion).Single();
        using var documento = JsonDocument.Parse((string)fila["CalculoJson"]);
        return new PlanPagoActivado((int)fila["IdPlan"], (int)fila["IdPropiedad"], (int)fila["IdDeclaracion"],
            (int)fila["IdVersionTecnica"], (int)fila["IdConfiguracion"],
            DateOnly.FromDateTime((DateTime)fila["FechaActivacion"]),
            DateOnly.FromDateTime((DateTime)fila["PrimerPeriodo"]), (string)fila["EstadoPropiedad"],
            documento.RootElement.Clone());
    }

    public IReadOnlyList<HistorialPlanPago> Historial(int cuenta, int finca, DateOnly? desde, DateOnly? hasta)
    {
        var operacion = new SqlOperation { ProcedureName = "dbo.SP_OBTENER_HISTORIAL_PLAN_PAGO" };
        operacion.AddIntParam("IdCuentaAcceso", cuenta);
        operacion.AddIntParam("IdPropiedad", finca);
        AgregarFecha(operacion, "Desde", desde);
        AgregarFecha(operacion, "Hasta", hasta);
        return SqlDao.GetInstance().ExecuteStoredProcedureWithQuery(operacion).Select(Leer).ToList();
    }

    private static HistorialPlanPago Leer(Dictionary<string, object> fila)
    {
        using var documento = JsonDocument.Parse((string)fila["CalculoJson"]);
        return new HistorialPlanPago((int)fila["IdPlan"], fila["IdPago"] as int?,
            DateOnly.FromDateTime((DateTime)fila["Periodo"]), (string)fila["Tipo"],
            (int)fila["IdVersionTecnica"], (int)fila["IdConfiguracion"], documento.RootElement.Clone());
    }

    private static void AgregarFecha(SqlOperation operacion, string nombre, DateOnly? fecha)
    {
        if (fecha.HasValue)
            operacion.parameters.Add(new SqlParameter("@" + nombre, SqlDbType.Date)
                { Value = fecha.Value.ToDateTime(TimeOnly.MinValue) });
    }
}
