using DataAccess.Crud;
using DTO;

namespace AppLogic;

public interface IPlanPagoManager
{
    PlanPagoActivado Activar(int cuenta, ActivarPlanPagoRequest datos);
    IReadOnlyList<HistorialPlanPago> Historial(int cuenta, int finca, DateOnly? desde, DateOnly? hasta);
}

public sealed class PlanPagoManager : IPlanPagoManager
{
    public PlanPagoActivado Activar(int cuenta, ActivarPlanPagoRequest datos)
    {
        ArgumentNullException.ThrowIfNull(datos);
        if (cuenta <= 0 || datos.IdPropiedad <= 0 || datos.IdVersionTecnica <= 0)
            throw new ArgumentException("Indique la cuenta, la finca y la versión técnica aprobada.");
        return new PlanPagoCrud().Activar(cuenta, datos.IdPropiedad, datos.IdVersionTecnica);
    }

    public IReadOnlyList<HistorialPlanPago> Historial(int cuenta, int finca, DateOnly? desde, DateOnly? hasta)
    {
        if (cuenta <= 0 || finca <= 0)
            throw new ArgumentException("Indique una cuenta y una finca válidas.");
        if (desde is { Day: not 1 } || hasta is { Day: not 1 } || desde > hasta)
            throw new ArgumentException("Indique un rango válido de períodos con fechas del día 1.");
        return new PlanPagoCrud().Historial(cuenta, finca, desde, hasta);
    }
}
