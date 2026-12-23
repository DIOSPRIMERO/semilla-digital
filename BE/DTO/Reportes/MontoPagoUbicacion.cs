namespace DTO
{
    // tarea 135: montos pagados de un mes en un distrito (reporte financiero por ubicación)
    public class MontoPagoUbicacion
    {
        public string Provincia { get; set; } = string.Empty;
        public string Canton { get; set; } = string.Empty;
        public string Distrito { get; set; } = string.Empty;
        public int Fincas { get; set; }
        public int Pagos { get; set; }
        public decimal MontoBruto { get; set; }
        public decimal MontoNeto { get; set; }
    }

    // un mes que tiene pagos registrados
    public class PeriodoPago
    {
        public int Anio { get; set; }
        public int Mes { get; set; }
    }
}
