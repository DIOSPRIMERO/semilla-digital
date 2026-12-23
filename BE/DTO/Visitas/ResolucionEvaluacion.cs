using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace DTO;

// Contrato del PR45: permite enviar la ultima correccion tecnica junto con la decision.
// Si se omiten los datos tecnicos, se resuelve la version que ya estaba guardada.
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public class ResolucionEvaluacion : BaseClass
{
    [Range(1, int.MaxValue)]
    public int IdAsignacion { get; set; }

    [JsonIgnore]
    public int IdCuentaIngeniero { get; set; }

    public decimal? HectareasValidadas { get; set; }
    public string? PendienteValidada { get; set; }
    public bool? TieneRiosQuebradasValidado { get; set; }
    public int? CantidadNacientesValidada { get; set; }
    public string? TipoVegetacionValidada { get; set; }
    public string? VegetacionOtraValidada { get; set; }
    public string? UsoSueloValidado { get; set; }
    public string? Observaciones { get; set; }

    [Required]
    [RegularExpression("^(Aprobada|Rechazada)$", ErrorMessage = "La decisión debe ser Aprobada o Rechazada.")]
    public string Resultado { get; set; } = "";

    [MaxLength(1000)]
    public string? MotivoRechazo { get; set; }

}

public sealed class DictamenEvaluacion : ResolucionEvaluacion
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public CalculoPago? Calculo { get; set; }
    public int IdDeclaracion { get; set; }
    public int IdPropiedad { get; set; }
    public int? IdCuentaResponsable { get; set; }
    public DateTime? FechaBorrador { get; set; }
    public DateTime? FechaDecision { get; set; }
    public bool TieneDiscrepancias { get; set; }
    public string? EstadoPropiedad { get; set; }
    public DateTime FechaEvaluacion { get; set; }
}
