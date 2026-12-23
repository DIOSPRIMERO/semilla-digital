using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace DTO;

public sealed class ActivarPlanPagoRequest
{
    [Range(1, int.MaxValue)]
    public int IdPropiedad { get; init; }

    [Range(1, int.MaxValue)]
    public int IdVersionTecnica { get; init; }
}

public sealed record PlanPagoActivado(int IdPlan, int IdPropiedad, int IdDeclaracion, int IdVersionTecnica,
    int IdConfiguracion, DateOnly FechaActivacion, DateOnly PrimerPeriodo, string EstadoPropiedad, JsonElement Calculo);
