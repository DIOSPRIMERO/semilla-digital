namespace DTO
{
    // task 131: una finca evaluada en el reporte del ingeniero
    public class FincaReporte : BaseClass
    {
        public int IdPropiedad { get; set; }
        public string Finca { get; set; } = string.Empty;
        public string Provincia { get; set; } = string.Empty;
        public string Canton { get; set; } = string.Empty;
        public string Distrito { get; set; } = string.Empty;
        public decimal Hectareas { get; set; }
        public DateTime FechaEvaluacion { get; set; }
        public string Resultado { get; set; } = string.Empty;
    }
}
