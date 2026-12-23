using System.Text.Json;

namespace FE_PSA.Web.Models.Pagos
{
    // una entrada del historial: tipo "Proyeccion" (primer período del plan) o "PagoRegistrado".
    // Calculo llega tal como lo guarda el API (PascalCase) y su forma depende del tipo.
    public class HistorialPagoApi
    {
        public int IdPlan { get; set; }
        public int? IdPago { get; set; }
        public string Periodo { get; set; } = string.Empty;
        public string Tipo { get; set; } = string.Empty;
        public int IdVersionTecnica { get; set; }
        public int IdConfiguracion { get; set; }
        public JsonElement Calculo { get; set; }
    }
}
