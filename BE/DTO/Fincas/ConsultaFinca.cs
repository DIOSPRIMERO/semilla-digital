namespace DTO
{
    // una finca en la lista del administrador; Id = IdPropiedad
    public class FincaResumen : BaseClass
    {
        public string? Nombre { get; set; }
        public string Estado { get; set; } = string.Empty;
        public DateTime FechaRegistro { get; set; }   // UTC
        public string Propietario { get; set; } = string.Empty;
        public string Provincia { get; set; } = string.Empty;
        public string Canton { get; set; } = string.Empty;
        public string Distrito { get; set; } = string.Empty;
        public decimal Hectareas { get; set; }
    }

    // detalle para el administrador y el ingeniero; Id = IdPropiedad
    public class FincaDetalle : FincaResumen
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
        public List<FotoFinca> Fotos { get; set; } = new();

        public string? EstadoVisita { get; set; }
        public string? Ingeniero { get; set; }
        public DecisionFinca? Decision { get; set; }   // null si todavía no se resuelve
        public PlanFinca? Plan { get; set; }           // null si no hay aprobación
    }

    public class FotoFinca
    {
        public int NumeroFoto { get; set; }
        public string UrlSegura { get; set; } = string.Empty;
        public string NombreArchivo { get; set; } = string.Empty;
        public string? Observacion { get; set; }
    }

    public class DecisionFinca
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
        public List<FotoFinca> Evidencias { get; set; } = new();
    }

    // IdPlan es null mientras el administrador no lo active
    public class PlanFinca
    {
        public int? IdPlan { get; set; }
        public int IdVersionTecnica { get; set; }
        public string Estado { get; set; } = string.Empty;
        public decimal? PagoMensual { get; set; }
        public DateTime? FechaActivacion { get; set; }
        public DateTime? ProximoPago { get; set; }
    }

    // una fila de la pantalla Pagos del administrador; Id = IdPropiedad
    public class PlanPagoResumen : BaseClass
    {
        public string? Nombre { get; set; }
        public string Propietario { get; set; } = string.Empty;
        public int IdVersionTecnica { get; set; }
        public int? IdPlan { get; set; }
        public string EstadoPlan { get; set; } = string.Empty;   // Pendiente, Activo o Inactivo
        public decimal? PagoMensual { get; set; }
        public DateTime? ProximoPago { get; set; }
        public DateTime? UltimoPago { get; set; }
        public bool PagoPendienteMes { get; set; }
    }
}
