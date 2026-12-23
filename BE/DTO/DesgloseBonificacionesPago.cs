namespace DTO;

// Conciliación: suma de los cuatro bonos + AjusteRedondeo - MontoReduccionPorTope = MontoReconocido.
// La reducción por tope es positiva; el ajuste de redondeo conserva su signo.
public sealed record DesgloseBonificacionesPago(
    BonificacionPago Vegetacion,
    BonificacionPago RiosQuebradas,
    BonificacionPago Nacientes,
    BonificacionPago Pendiente,
    decimal PorcentajeCalculado,
    decimal TopePct,
    decimal PorcentajeReconocido,
    decimal MontoSinTope,
    decimal MontoReconocido,
    decimal MontoReduccionPorTope,
    decimal AjusteRedondeo);
