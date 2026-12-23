namespace Pruebas.Integracion
{
    // las pruebas con base usan las cuentas de demostración (Database/Base/03_datos_demo.sql)
    // la cadena de conexión viene en la variable de entorno PRUEBAS_SQL
    public static class ConfiguracionPruebas
    {
        public const string Clave = "Demo2026!";
        public const string CorreoPropietario = "ana.rojas@example.com";
        public const string CorreoIngeniero = "laura.campos@example.com";
        public const string CorreoAdministrador = "admin@example.com";

        public static string Cadena => Environment.GetEnvironmentVariable("PRUEBAS_SQL") ?? string.Empty;

        public const string MotivoOmitida = "Falta la variable PRUEBAS_SQL con la conexión a una base de demostración.";
    }

    // sin base configurada la prueba se omite en vez de fallar
    public sealed class FactBaseDatosAttribute : FactAttribute
    {
        public FactBaseDatosAttribute()
        {
            if (ConfiguracionPruebas.Cadena.Length == 0)
                Skip = ConfiguracionPruebas.MotivoOmitida;
        }
    }

    public sealed class TheoryBaseDatosAttribute : TheoryAttribute
    {
        public TheoryBaseDatosAttribute()
        {
            if (ConfiguracionPruebas.Cadena.Length == 0)
                Skip = ConfiguracionPruebas.MotivoOmitida;
        }
    }
}
