using FE_PSA.Web.Models.Fincas;
using FE_PSA.Web.Models.Visitas;

namespace FE_PSA.Web.Models.Panel
{
    // GET api/Panel/{rol}
    public class PanelAdministradorApi
    {
        public int IngenierosPorAprobar { get; set; }
        public int FincasPorEvaluar { get; set; }
        public int VisitasEnCurso { get; set; }
        public int PlanesPorActivar { get; set; }
        public int FincasActivas { get; set; }
        public decimal MontoMes { get; set; }
    }

    public class PanelIngenieroApi
    {
        public int FincasEnCola { get; set; }
        public int PorAceptar { get; set; }
        public int VisitasAsignadas { get; set; }
        public int EvaluacionesEnCurso { get; set; }
        public int EvaluadasMes { get; set; }
    }

    public class PanelDuenoApi
    {
        public int FincasRegistradas { get; set; }
        public int PendientesEvaluacion { get; set; }
        public int FincasActivas { get; set; }
        public decimal PagoMes { get; set; }
    }

    // lo que muestra cada panel: los totales y su tabla
    public record ActividadReciente(string Fecha, string Usuario, string Accion, string Entidad);
    public record PanelAdministradorViewModel(PanelAdministradorApi Totales, IReadOnlyList<ActividadReciente> Actividad);
    public record PanelIngenieroViewModel(PanelIngenieroApi Totales, IReadOnlyList<AsignacionIngenieroApi> Visitas);
    public record PanelDuenoViewModel(PanelDuenoApi Totales, IReadOnlyList<PropiedadDuenoApi> Fincas);
}
