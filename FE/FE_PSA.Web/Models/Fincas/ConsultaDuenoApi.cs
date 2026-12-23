namespace FE_PSA.Web.Models.Fincas
{
    // una finca del propietario según api/Finca/Mias; las fechas llegan en UTC
    public class PropiedadDuenoApi
    {
        public int IdPropiedad { get; set; }
        public string? Nombre { get; set; }
        public string Estado { get; set; } = string.Empty;
        public DateTime FechaRegistro { get; set; }
        public decimal? Hectareas { get; set; }
        public string? Provincia { get; set; }
        public string? Canton { get; set; }
        public string? Distrito { get; set; }
        public string? Direccion { get; set; }
    }

    // resultado de la evaluación resuelta de una finca según api/Finca/{id}/evaluacion
    public class ResultadoEvaluacionDuenoApi
    {
        public int IdVersionTecnica { get; set; }
        public string Resultado { get; set; } = string.Empty;
        public DateTime FechaEvaluacion { get; set; }
        public string Ingeniero { get; set; } = string.Empty;
        public string? MotivoRechazo { get; set; }
        public string? Observaciones { get; set; }
        public bool TieneDiscrepancias { get; set; }
        public decimal HectareasDeclaradas { get; set; }
        public decimal? HectareasValidadas { get; set; }
        public string? PendienteDeclarada { get; set; }
        public string? PendienteValidada { get; set; }
        public bool TieneRiosQuebradasDeclarado { get; set; }
        public bool TieneRiosQuebradasValidado { get; set; }
        public int CantidadNacientesDeclarada { get; set; }
        public int CantidadNacientesValidada { get; set; }
        public string? TipoVegetacionDeclarado { get; set; }
        public string? TipoVegetacionValidada { get; set; }
        public string? VegetacionOtraDeclarada { get; set; }
        public string? VegetacionOtraValidada { get; set; }
        public string? UsoSueloDeclarado { get; set; }
        public string? UsoSueloValidado { get; set; }
        public List<EvidenciaResultadoApi> Evidencias { get; set; } = new();
    }

    public class EvidenciaResultadoApi
    {
        public string? TipoEvidencia { get; set; }
        public string? UrlSegura { get; set; }
        public string? NombreArchivo { get; set; }
        public string? Formato { get; set; }
        public string? Observacion { get; set; }
    }
}
