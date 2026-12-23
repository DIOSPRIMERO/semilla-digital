using System.Globalization;

namespace FE_PSA.Web.Services
{
    // el API guarda y devuelve UTC; Costa Rica es UTC-6 todo el año (sin horario de verano)
    public static class FechaCostaRica
    {
        private static readonly TimeSpan Desfase = TimeSpan.FromHours(-6);

        public static DateTime DesdeUtc(DateTime fecha)
        {
            var utc = fecha.Kind == DateTimeKind.Local ? fecha.ToUniversalTime() : fecha;
            return DateTime.SpecifyKind(utc + Desfase, DateTimeKind.Unspecified);
        }

        public static DateOnly Dia(DateTime fechaUtc) => DateOnly.FromDateTime(DesdeUtc(fechaUtc));

        public static string Fecha(DateTime fechaUtc)
            => DesdeUtc(fechaUtc).ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

        public static string Hora(DateTime fechaUtc)
            => DesdeUtc(fechaUtc).ToString("HH:mm", CultureInfo.InvariantCulture);
    }
}
