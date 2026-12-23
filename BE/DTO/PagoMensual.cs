namespace DTO;

public sealed record PagoMensualRegistrado(int IdPlan, int IdPago, DateOnly Periodo, bool Creado);
public sealed record FalloPagoMensual(int IdPlan, int Codigo, string Mensaje);
public sealed record GeneracionMensual(DateOnly Periodo, IReadOnlyList<PagoMensualRegistrado> Pagos,
    IReadOnlyList<FalloPagoMensual> Fallos);
