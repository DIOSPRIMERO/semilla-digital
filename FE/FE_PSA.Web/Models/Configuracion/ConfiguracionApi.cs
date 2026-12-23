namespace FE_PSA.Web.Models.Configuracion
{
    // GET api/Configuracion/pago/vigente
    // también es lo que envía la pantalla: Id es la versión que se consultó antes de editar
    public class ParametrosPagoApi
    {
        public int Id { get; set; }
        public decimal? TarifaPorHectarea { get; set; }
        public decimal? BonificacionBosquePrimarioPct { get; set; }
        public decimal? BonificacionBosqueSecundarioPct { get; set; }
        public decimal? BonificacionPlantacionPct { get; set; }
        public decimal? BonificacionRiosQuebradasPct { get; set; }
        public decimal? BonificacionPorNacientePct { get; set; }
        public decimal? BonificacionPendienteInclinadaPct { get; set; }
        public decimal? BonificacionPendienteMuyInclinadaPct { get; set; }
        public decimal? TopeBonificacionPct { get; set; }
        public decimal? DeduccionPlataformaPct { get; set; }
        public decimal? DeduccionIngenieroPct { get; set; }
    }

    // GET api/Configuracion/pago/historial; la fecha llega en UTC
    public class CambioConfiguracionApi
    {
        public DateTime Fecha { get; set; }
        public string Usuario { get; set; } = string.Empty;
        public string Parametro { get; set; } = string.Empty;
        public decimal Antes { get; set; }
        public decimal Despues { get; set; }
    }

    // GET api/Catalogo
    public class CatalogoItemApi
    {
        public int Id { get; set; }
        public string Catalogo { get; set; } = string.Empty;
        public string Codigo { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public bool EsSistema { get; set; }
        public bool Activo { get; set; }
    }

    // Id = 0 agrega
    public record SolicitudGuardarItem(int Id, string? Catalogo, string? Codigo, string? Descripcion);
    public record SolicitudEstadoItem(int Id, bool Activo);
}
