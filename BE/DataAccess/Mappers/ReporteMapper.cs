using DataAccess.Dao;
using DataAccess.Mappers.Interfaces;
using DTO;

namespace DataAccess.Mappers
{
    public class ReporteMapper : IObjectMapper
    {
        public SqlOperation GetReporteIngenieroStatement(int idCuentaIngeniero, int? mes, int anio)
        {
            var operation = new SqlOperation { ProcedureName = "SP_OBTENER_REPORTE_INGENIERO" };
            operation.AddIntParam("IdCuentaIngeniero", idCuentaIngeniero);
            operation.AddIntParam("Anio", anio);
            // sin mes el SP usa NULL y trae todo el año
            if (mes != null)
                operation.AddIntParam("Mes", mes.Value);
            return operation;
        }

        public BaseClass BuildObject(Dictionary<string, object> row)
        {
            var finca = new FincaReporte();
            finca.IdPropiedad = Convert.ToInt32(row["IdPropiedad"]);
            finca.Finca = row["Finca"].ToString()!;
            finca.Provincia = row["Provincia"].ToString()!;
            finca.Canton = row["Canton"].ToString()!;
            finca.Distrito = row["Distrito"].ToString()!;
            finca.Hectareas = Convert.ToDecimal(row["Hectareas"]);
            // viene en UTC, el FE la pasa a hora de Costa Rica
            finca.FechaEvaluacion = DateTime.SpecifyKind(Convert.ToDateTime(row["FechaEvaluacion"]), DateTimeKind.Utc);
            finca.Resultado = row["Resultado"].ToString()!;
            return finca;
        }

        public List<BaseClass> BuildObjects(List<Dictionary<string, object>> rows)
        {
            var lista = new List<BaseClass>();
            foreach (var row in rows)
            {
                lista.Add(BuildObject(row));
            }
            return lista;
        }
    }
}
