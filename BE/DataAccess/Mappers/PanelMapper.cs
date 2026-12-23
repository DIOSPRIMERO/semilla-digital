using DataAccess.Dao;
using DTO;

namespace DataAccess.Mappers
{
    // totales del panel de inicio (Database/StoredProcedures/SP_panel_inicio.sql)
    public class PanelMapper
    {
        public SqlOperation GetPanelStatement(string procedimiento, int idCuenta)
        {
            var operation = new SqlOperation { ProcedureName = procedimiento };
            operation.AddIntParam("IdCuentaAcceso", idCuenta);
            return operation;
        }

        public PanelAdministrador BuildAdministrador(Dictionary<string, object> row) => new()
        {
            IngenierosPorAprobar = row.Entero("IngenierosPorAprobar"),
            FincasPorEvaluar = row.Entero("FincasPorEvaluar"),
            VisitasEnCurso = row.Entero("VisitasEnCurso"),
            PlanesPorActivar = row.Entero("PlanesPorActivar"),
            FincasActivas = row.Entero("FincasActivas"),
            MontoMes = row.Decimal("MontoMes")
        };

        public PanelIngeniero BuildIngeniero(Dictionary<string, object> row) => new()
        {
            FincasEnCola = row.Entero("FincasEnCola"),
            PorAceptar = row.Entero("PorAceptar"),
            VisitasAsignadas = row.Entero("VisitasAsignadas"),
            EvaluacionesEnCurso = row.Entero("EvaluacionesEnCurso"),
            EvaluadasMes = row.Entero("EvaluadasMes")
        };

        public PanelDueno BuildDueno(Dictionary<string, object> row) => new()
        {
            FincasRegistradas = row.Entero("FincasRegistradas"),
            PendientesEvaluacion = row.Entero("PendientesEvaluacion"),
            FincasActivas = row.Entero("FincasActivas"),
            PagoMes = row.Decimal("PagoMes")
        };
    }
}
