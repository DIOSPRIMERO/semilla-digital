namespace DTO
{
    // totales del panel de inicio de cada rol (SP_panel_inicio.sql)
    public class PanelAdministrador : BaseClass
    {
        public int IngenierosPorAprobar { get; set; }
        public int FincasPorEvaluar { get; set; }
        public int VisitasEnCurso { get; set; }
        public int PlanesPorActivar { get; set; }
        public int FincasActivas { get; set; }
        public decimal MontoMes { get; set; }
    }

    public class PanelIngeniero : BaseClass
    {
        public int FincasEnCola { get; set; }
        public int PorAceptar { get; set; }
        public int VisitasAsignadas { get; set; }
        public int EvaluacionesEnCurso { get; set; }
        public int EvaluadasMes { get; set; }
    }

    public class PanelDueno : BaseClass
    {
        public int FincasRegistradas { get; set; }
        public int PendientesEvaluacion { get; set; }
        public int FincasActivas { get; set; }
        public decimal PagoMes { get; set; }
    }
}
