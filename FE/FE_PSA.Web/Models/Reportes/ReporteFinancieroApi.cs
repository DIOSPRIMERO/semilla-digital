namespace FE_PSA.Web.Models.Reportes
{
    // datos que devuelve el API del reporte financiero por ubicación

    // GET api/ReporteFinanciero: una fila por distrito
    public class MontoPagoUbicacionApi
    {
        public string Provincia { get; set; } = string.Empty;
        public string Canton { get; set; } = string.Empty;
        public string Distrito { get; set; } = string.Empty;
        public int Fincas { get; set; }
        public int Pagos { get; set; }
        public decimal MontoBruto { get; set; }
        public decimal MontoNeto { get; set; }
    }

    // GET api/ReporteFinanciero/Periodos
    public class PeriodoPagoApi
    {
        public int Anio { get; set; }
        public int Mes { get; set; }
    }
}
