namespace FE_PSA.Web.Models.Fincas
{
    // GET api/ConsultaFinca; Id = IdPropiedad y las fechas llegan en UTC
    public class FincaResumenApi
    {
        public int Id { get; set; }
        public string? Nombre { get; set; }
        public string Estado { get; set; } = string.Empty;
        public DateTime FechaRegistro { get; set; }
        public string Propietario { get; set; } = string.Empty;
        public string Provincia { get; set; } = string.Empty;
        public string Canton { get; set; } = string.Empty;
        public string Distrito { get; set; } = string.Empty;
        public decimal Hectareas { get; set; }
    }

    // GET api/ConsultaFinca/{id}
    public class FincaDetalleApi : FincaResumenApi
    {
        public int NumeroEnvio { get; set; }
        public DateTime FechaEnvio { get; set; }
        public decimal Latitud { get; set; }
        public decimal Longitud { get; set; }
        public string Direccion { get; set; } = string.Empty;
        public string PendienteDeclarada { get; set; } = string.Empty;
        public bool TieneRiosQuebradas { get; set; }
        public int CantidadNacientes { get; set; }
        public string TipoVegetacion { get; set; } = string.Empty;
        public string? VegetacionOtra { get; set; }
        public string UsoSuelo { get; set; } = string.Empty;
        public string? ComentarioDueno { get; set; }
        public List<FotoFincaApi> Fotos { get; set; } = new();
        public string? EstadoVisita { get; set; }
        public string? Ingeniero { get; set; }
        public DecisionFincaApi? Decision { get; set; }
        public PlanFincaApi? Plan { get; set; }
    }

    public class FotoFincaApi
    {
        public int NumeroFoto { get; set; }
        public string UrlSegura { get; set; } = string.Empty;
        public string NombreArchivo { get; set; } = string.Empty;
        public string? Observacion { get; set; }
    }

    public class DecisionFincaApi
    {
        public int IdVersionTecnica { get; set; }
        public string Resultado { get; set; } = string.Empty;
        public string? MotivoRechazo { get; set; }
        public string? Observaciones { get; set; }
        public DateTime FechaEvaluacion { get; set; }
        public bool TieneDiscrepancias { get; set; }
        public decimal? HectareasValidadas { get; set; }
        public string PendienteValidada { get; set; } = string.Empty;
        public bool TieneRiosQuebradasValidado { get; set; }
        public int CantidadNacientesValidada { get; set; }
        public string TipoVegetacionValidada { get; set; } = string.Empty;
        public string? VegetacionOtraValidada { get; set; }
        public string UsoSueloValidado { get; set; } = string.Empty;
        public List<FotoFincaApi> Evidencias { get; set; } = new();
    }

    // IdPlan es null mientras el administrador no lo active
    public class PlanFincaApi
    {
        public int? IdPlan { get; set; }
        public int IdVersionTecnica { get; set; }
        public string Estado { get; set; } = string.Empty;
        public decimal? PagoMensual { get; set; }
        public DateTime? FechaActivacion { get; set; }
        public DateTime? ProximoPago { get; set; }
    }

    // GET api/Finca/{id}/declaraciones, del envío más reciente al primero
    public class DeclaracionGuardadaApi : SolicitudDeclaracionFinca
    {
        public int NumeroEnvio { get; set; }
        public DateTime FechaEnvio { get; set; }
    }
}
