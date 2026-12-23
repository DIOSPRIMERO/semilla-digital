using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace DTO;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public class VersionTecnicaRequest
{
    [Range(1, int.MaxValue,
        ErrorMessage = "Indique una asignación válida.")]
    public int IdAsignacion { get; set; }

    [Range(typeof(decimal), "0.0001", "99999999.9999", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "Las hectáreas deben estar entre 0,0001 y 99999999,9999.")]
    public decimal? HectareasValidadas { get; set; }

    // Contrato actual: un dato omitido conserva el valor de la declaración vinculada.
    [MaxLength(30)]
    [RegularExpression(
        "^(Plana|Inclinada|MuyInclinada)$",
        ErrorMessage = "La pendiente debe ser Plana, Inclinada o MuyInclinada.")]
    public string? PendienteValidada { get; set; }

    public bool? TieneRiosQuebradasValidado { get; set; }

    [Range(0, int.MaxValue,
        ErrorMessage = "La cantidad de nacientes no puede ser negativa.")]
    public int? CantidadNacientesValidada { get; set; }

    [MaxLength(40)]
    [RegularExpression(
        "^(BosquePrimario|BosqueSecundario|Plantacion|Otra)$",
        ErrorMessage = "La vegetación debe ser BosquePrimario, BosqueSecundario, Plantacion u Otra.")]
    public string? TipoVegetacionValidada { get; set; }

    [MaxLength(200)]
    public string? VegetacionOtraValidada { get; set; }

    [MaxLength(100)]
    public string? UsoSueloValidado { get; set; }

    [MaxLength(2000)]
    public string? Observaciones { get; set; }

}

public class VersionTecnicaResultado : BaseClass
{

    public decimal? HectareasValidadas { get; set; }

    public int IdAsignacion { get; set; }

    public int IdDeclaracion { get; set; }

    public int IdPropiedad { get; set; }

    public string PendienteValidada { get; set; } = "";

    public bool TieneRiosQuebradasValidado { get; set; }

    public int CantidadNacientesValidada { get; set; }

    public string TipoVegetacionValidada { get; set; } = "";

    public string? VegetacionOtraValidada { get; set; }

    public string UsoSueloValidado { get; set; } = "";

    public bool TieneDiscrepancias { get; set; }

    public string? Observaciones { get; set; }

    public string? Resultado { get; set; }

    public string? MotivoRechazo { get; set; }

    public DateTime FechaEvaluacion { get; set; }
}
