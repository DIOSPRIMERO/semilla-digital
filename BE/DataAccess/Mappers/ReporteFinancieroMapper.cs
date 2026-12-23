using DataAccess.Dao;
using DTO;

namespace DataAccess.Mappers
{
    // consultas del reporte financiero (Database/StoredProcedures/SP_reporte_financiero.sql)
    public class ReporteFinancieroMapper
    {
        public SqlOperation GetReporteStatement(int anio, int mes, string? provincia, string? canton, string? distrito)
        {
            var operation = new SqlOperation { ProcedureName = "SP_OBTENER_REPORTE_FINANCIERO" };
            operation.AddIntParam("Anio", anio);
            operation.AddIntParam("Mes", mes);
            // los filtros vacíos se omiten: el procedimiento usa NULL por defecto
            if (provincia != null) operation.AddVarcharParam("Provincia", provincia);
            if (canton != null) operation.AddVarcharParam("Canton", canton);
            if (distrito != null) operation.AddVarcharParam("Distrito", distrito);
            return operation;
        }

        public SqlOperation GetPeriodosStatement()
        {
            return new SqlOperation { ProcedureName = "SP_OBTENER_PERIODOS_REPORTE_FINANCIERO" };
        }

        public MontoPagoUbicacion BuildMonto(Dictionary<string, object> row)
        {
            return new MontoPagoUbicacion
            {
                Provincia = row["Provincia"].ToString()!,
                Canton = row["Canton"].ToString()!,
                Distrito = row["Distrito"].ToString()!,
                Fincas = Convert.ToInt32(row["Fincas"]),
                Pagos = Convert.ToInt32(row["Pagos"]),
                MontoBruto = Convert.ToDecimal(row["MontoBruto"]),
                MontoNeto = Convert.ToDecimal(row["MontoNeto"])
            };
        }

        public PeriodoPago BuildPeriodo(Dictionary<string, object> row)
        {
            return new PeriodoPago
            {
                Anio = Convert.ToInt32(row["Anio"]),
                Mes = Convert.ToInt32(row["Mes"])
            };
        }
    }
}
