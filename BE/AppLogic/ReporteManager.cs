using DataAccess.Crud;
using DTO;

namespace AppLogic
{
    // task 131: reporte del ingeniero con filtro mensual o anual
    public class ReporteManager
    {
        public List<FincaReporte> ObtenerReporteIngeniero(int idCuentaIngeniero, string? periodo, int? mes, int anio)
        {
            if (idCuentaIngeniero <= 0)
                throw new Exception("Se requiere la cuenta del ingeniero.");

            if (periodo != "mensual" && periodo != "anual")
                throw new Exception("El período debe ser mensual o anual.");

            if (anio < 2000 || anio > 2100)
                throw new Exception("Indique un año válido.");

            // en el anual no se usa el mes
            if (periodo == "anual")
                mes = null;
            else if (mes == null || mes < 1 || mes > 12)
                throw new Exception("Indique un mes entre 1 y 12.");

            return new ReporteCrud().ObtenerReporteIngeniero(idCuentaIngeniero, mes, anio);
        }
    }
}
