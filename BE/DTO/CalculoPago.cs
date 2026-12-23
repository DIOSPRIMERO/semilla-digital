namespace DTO;

public sealed record CalculoPago(int IdConfiguracionPago, decimal HectareasAplicadas, decimal TarifaAplicada,
    decimal PagoBase, DesgloseBonificacionesPago Bonificaciones, DesgloseDeduccionesPago Deducciones);

public sealed record DesgloseDeduccionesPago(decimal MontoBruto, decimal PlataformaPct, decimal IngenieroPct,
    decimal MontoPlataforma, decimal MontoIngeniero, decimal AjusteRedondeoIngeniero,
    decimal MontoTotalDeducciones, decimal MontoNeto);
