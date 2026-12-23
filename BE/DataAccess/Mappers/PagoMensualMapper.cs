using System.Data;
using DataAccess.Dao;
using DTO;
using Microsoft.Data.SqlClient;

namespace DataAccess.Mappers;

public sealed class PagoMensualMapper
{
    public SqlOperation Planes(int cuenta, DateOnly periodo) => Operacion("dbo.SP_OBTENER_PLANES_MENSUALIDAD", cuenta, periodo);

    public SqlOperation Generar(int cuenta, int plan, DateOnly periodo)
    {
        var operacion = Operacion("dbo.SP_GENERAR_PAGO_MENSUAL", cuenta, periodo);
        operacion.AddIntParam("IdPlan", plan);
        return operacion;
    }

    public PagoMensualRegistrado Leer(Dictionary<string, object> fila) => new((int)fila["IdPlan"],
        (int)fila["IdPago"], DateOnly.FromDateTime((DateTime)fila["Periodo"]), (bool)fila["Creado"]);

    private static SqlOperation Operacion(string procedimiento, int cuenta, DateOnly periodo)
    {
        var operacion = new SqlOperation { ProcedureName = procedimiento };
        operacion.AddIntParam("IdCuentaAdministrador", cuenta);
        operacion.parameters.Add(new SqlParameter("@Periodo", SqlDbType.Date)
            { Value = periodo.ToDateTime(TimeOnly.MinValue) });
        return operacion;
    }
}
