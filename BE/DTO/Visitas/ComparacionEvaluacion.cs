namespace DTO
{
    // tasks 85 y 89: lo declarado por el dueño junto a lo evaluado por el ingeniero
    public class ComparacionEvaluacion : BaseClass
    {
        public int IdAsignacion { get; set; }
        public int IdPropiedad { get; set; }
        public int IdDeclaracion { get; set; }
        public int NumeroEnvio { get; set; }

        // task 89: quién registró cada versión y cuándo
        public string DeclaradoPor { get; set; } = string.Empty;
        public DateTime FechaDeclaracion { get; set; }
        public string EvaluadoPor { get; set; } = string.Empty;
        public DateTime? FechaEvaluacion { get; set; }

        // false si el ingeniero todavía no guarda la evaluación
        public bool TieneEvaluacion { get; set; }
        public string? Resultado { get; set; }

        // task 85: cada campo con sus dos valores y si cambió
        // sin discrepancias en la versión técnica solo se muestra lo declarado (#86)
        public bool TieneDiscrepancias { get; set; }
        public string? Mensaje { get; set; }
        public int CantidadDiferencias { get; set; }
        public List<CampoComparado> Campos { get; set; } = new List<CampoComparado>();
    }

    public class CampoComparado
    {
        public string Campo { get; set; } = string.Empty;
        public string Etiqueta { get; set; } = string.Empty;
        public string Declarado { get; set; } = string.Empty;
        public string? Evaluado { get; set; }
        public bool EsDiferente { get; set; }
        public string DeclaradoPor { get; set; } = string.Empty;
        public string? EvaluadoPor { get; set; }
    }

    // fila tal como la devuelve SP_OBTENER_COMPARACION_EVALUACION
    public class VersionesEvaluacion : BaseClass
    {
        public int IdAsignacion { get; set; }
        public int IdPropiedad { get; set; }
        public int IdDeclaracion { get; set; }
        public int NumeroEnvio { get; set; }
        public string NombreDueno { get; set; } = string.Empty;
        public DateTime FechaEnvio { get; set; }
        public string NombreIngeniero { get; set; } = string.Empty;

        public decimal Hectareas { get; set; }
        public string PendienteDeclarada { get; set; } = string.Empty;
        public bool TieneRiosQuebradas { get; set; }
        public int CantidadNacientes { get; set; }
        public string TipoVegetacion { get; set; } = string.Empty;
        public string? VegetacionOtra { get; set; }
        public string UsoSuelo { get; set; } = string.Empty;

        // null si todavía no hay versión técnica
        public int? IdVersionTecnica { get; set; }
        public decimal? HectareasValidadas { get; set; }
        public string? PendienteValidada { get; set; }
        public bool? TieneRiosQuebradasValidado { get; set; }
        public int? CantidadNacientesValidada { get; set; }
        public string? TipoVegetacionValidada { get; set; }
        public string? VegetacionOtraValidada { get; set; }
        public string? UsoSueloValidado { get; set; }
        public bool? TieneDiscrepancias { get; set; }
        public string? Resultado { get; set; }
        public DateTime? FechaEvaluacion { get; set; }
    }
}
