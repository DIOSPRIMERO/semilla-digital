using System.Globalization;

namespace FE_PSA.Web.Services
{
    // textos y formatos que comparten las vistas de fincas y pagos
    public static class TextosFinca
    {
        public static string Nombre(string? nombre, int idPropiedad)
            => string.IsNullOrWhiteSpace(nombre) ? $"Finca {idPropiedad}" : nombre;

        public static string Hectareas(decimal valor) => valor.ToString("0.####", CultureInfo.InvariantCulture);

        // ₡805 000
        public static string Colones(decimal monto)
            => "₡" + decimal.Round(monto).ToString("#,0", CultureInfo.InvariantCulture).Replace(',', ' ');

        public static string Nacientes(int cantidad) => cantidad > 0 ? $"Sí ({cantidad})" : "No";

        public static string SiNo(bool valor) => valor ? "Sí" : "No";

        public static string Pendiente(string codigo) => codigo == "MuyInclinada" ? "Muy inclinada" : codigo;

        public static string Vegetacion(string codigo, string? otra) => codigo switch
        {
            "BosquePrimario" => "Bosque primario",
            "BosqueSecundario" => "Bosque secundario",
            "Plantacion" => "Plantación forestal",
            "Otra" => string.IsNullOrWhiteSpace(otra) ? "Otra" : otra,
            _ => codigo
        };

        public static (string Texto, string Clase) Estado(string estado) => estado switch
        {
            "PendienteEvaluacion" => ("Pendiente de evaluación", "dash-estado--pendiente"),
            "Asignada" => ("Asignada", "dash-estado--asignada"),
            "EnEvaluacion" => ("En evaluación", "dash-estado--evaluacion"),
            "Aprobada" => ("Aprobada", "dash-estado--activa"),
            "Rechazada" => ("Rechazada", "dash-estado--rechazada"),
            "Activa" => ("Activa", "dash-estado--activa"),
            _ => (estado, "dash-estado--pendiente")
        };
    }
}
