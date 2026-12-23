using DataAccess.Crud;
using DTO;
using Microsoft.Data.SqlClient;

namespace AppLogic
{
    // tarea 135: montos pagados por provincia, cantón y distrito (PBI 45)
    public class ReporteFinancieroManager : IReporteFinancieroManager
    {
        private const int LargoUbicacion = 100;   // Provincia, Canton y Distrito de DeclaracionDueno

        public List<MontoPagoUbicacion> ObtenerReporte(int anio, int mes, string? provincia, string? canton, string? distrito)
        {
            if (anio < 2000 || anio > 2100 || mes < 1 || mes > 12)
                throw new Exception("Indique un mes y un año válidos.");

            provincia = Normalizar(provincia);
            canton = Normalizar(canton);
            distrito = Normalizar(distrito);

            // el filtro baja por niveles, igual que las listas de la pantalla
            if ((canton != null && provincia == null) || (distrito != null && canton == null))
                throw new Exception("Para filtrar por cantón indique la provincia, y para filtrar por distrito indique el cantón.");

            try
            {
                return new ReporteFinancieroCrud().ObtenerReporte(anio, mes, provincia, canton, distrito);
            }
            catch (SqlException ex) when (ex.Number is 52301 or 52302)
            {
                throw new Exception(ex.Number == 52301
                    ? "Indique un mes y un año válidos."
                    : "Para filtrar por cantón indique la provincia, y para filtrar por distrito indique el cantón.");
            }
        }

        public List<PeriodoPago> ObtenerPeriodos()
        {
            return new ReporteFinancieroCrud().ObtenerPeriodos();
        }

        private static string? Normalizar(string? valor)
        {
            if (string.IsNullOrWhiteSpace(valor)) return null;
            valor = valor.Trim();
            if (valor.Length > LargoUbicacion)
                throw new Exception("Seleccione una ubicación válida.");
            return valor;
        }
    }
}
