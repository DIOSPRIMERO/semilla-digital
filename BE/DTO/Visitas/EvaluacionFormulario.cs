namespace DTO
{
    // evaluación de una asignación (SP_OBTENER_EVALUACION_ASIGNACION); Id = IdAsignacion
    // lo declarado por el propietario y, si ya existe, la versión técnica guardada
    public class EvaluacionAsignacion : BaseClass
    {
        public string EstadoAsignacion { get; set; } = string.Empty;
        public int IdCuentaIngeniero { get; set; }
        public string NombreIngeniero { get; set; } = string.Empty;
        public int IdPropiedad { get; set; }
        public string? Nombre { get; set; }
        public string EstadoPropiedad { get; set; } = string.Empty;
        public string Provincia { get; set; } = string.Empty;
        public string Canton { get; set; } = string.Empty;
        public string Distrito { get; set; } = string.Empty;

        // declarado por el propietario
        public decimal Hectareas { get; set; }
        public string PendienteDeclarada { get; set; } = string.Empty;
        public bool TieneRiosQuebradas { get; set; }
        public int CantidadNacientes { get; set; }
        public string TipoVegetacion { get; set; } = string.Empty;
        public string? VegetacionOtra { get; set; }
        public string UsoSuelo { get; set; } = string.Empty;

        // null hasta el primer guardado
        public VersionTecnicaResultado? VersionTecnica { get; set; }
    }

    // POST api/Evaluacion/{idAsignacion}: el formulario envía todos los campos
    public class SolicitudEvaluacionFormulario
    {
        public decimal? HectareasValidadas { get; set; }
        public string? PendienteValidada { get; set; }            // Plana, Inclinada o MuyInclinada
        public bool? TieneRiosQuebradasValidado { get; set; }
        public int? CantidadNacientesValidada { get; set; }
        public string? TipoVegetacionValidada { get; set; }       // BosquePrimario, BosqueSecundario, Plantacion u Otra
        public string? VegetacionOtraValidada { get; set; }
        public string? UsoSueloValidado { get; set; }
        public string? Observaciones { get; set; }
    }
}
