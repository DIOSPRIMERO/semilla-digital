using DTO;

namespace AppLogic
{
    public interface IReporteFinancieroManager
    {
        List<MontoPagoUbicacion> ObtenerReporte(int anio, int mes, string? provincia, string? canton, string? distrito);
        List<PeriodoPago> ObtenerPeriodos();
    }
}
