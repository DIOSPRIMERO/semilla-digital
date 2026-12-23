namespace FE_PSA.Web.Models.Fincas;

// lo que devuelve GET api/ConsultaExterna/{idPropiedad} (tasks 79 a 81)
public class ConsultaExternaApi
{
    public int IdPropiedad { get; set; }
    public decimal TemperaturaC { get; set; }
    public int HumedadPct { get; set; }
    public decimal PrecipitacionMm { get; set; }
    public string Clima { get; set; } = string.Empty;
    public decimal ElevacionM { get; set; }
    public DateTime FechaConsulta { get; set; }
}
