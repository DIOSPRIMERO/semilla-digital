using System.Text.Json;

namespace DTO;

public sealed record HistorialPlanPago(int IdPlan, int? IdPago, DateOnly Periodo, string Tipo,
    int IdVersionTecnica, int IdConfiguracion, JsonElement Calculo);
