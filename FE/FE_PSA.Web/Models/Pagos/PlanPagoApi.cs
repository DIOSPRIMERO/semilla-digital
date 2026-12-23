namespace FE_PSA.Web.Models.Pagos
{
    // GET api/ConsultaFinca/Planes; Id = IdPropiedad
    public class PlanPagoApi
    {
        public int Id { get; set; }
        public string? Nombre { get; set; }
        public string Propietario { get; set; } = string.Empty;
        public int IdVersionTecnica { get; set; }
        public int? IdPlan { get; set; }
        public string EstadoPlan { get; set; } = string.Empty;
        public decimal? PagoMensual { get; set; }
        public DateTime? ProximoPago { get; set; }
        public DateTime? UltimoPago { get; set; }
        public bool PagoPendienteMes { get; set; }
    }

    // POST /PagosAdmin/Activar
    public record SolicitudActivarPlan(int IdPropiedad, int IdVersionTecnica);

    // POST api/Pago/generacion-mensual
    public class GeneracionMensualApi
    {
        public List<PagoGeneradoApi> Pagos { get; set; } = new();
        public List<FalloPagoApi> Fallos { get; set; } = new();
    }

    public class PagoGeneradoApi
    {
        public int IdPlan { get; set; }
        public bool Creado { get; set; }
    }

    public class FalloPagoApi
    {
        public int IdPlan { get; set; }
        public string Mensaje { get; set; } = string.Empty;
    }
}
