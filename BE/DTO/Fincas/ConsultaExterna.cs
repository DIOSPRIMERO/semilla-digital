namespace DTO
{
    // tasks 79 a 81: clima y elevación del punto registrado de la finca (Open-Meteo)
    public class ConsultaExterna : BaseClass
    {
        public int IdPropiedad { get; set; }
        public decimal Latitud { get; set; }
        public decimal Longitud { get; set; }
        public decimal TemperaturaC { get; set; }
        public int HumedadPct { get; set; }
        public decimal PrecipitacionMm { get; set; }
        public string Clima { get; set; } = string.Empty;
        public decimal ElevacionM { get; set; }
        public DateTime FechaConsulta { get; set; }
    }
}
