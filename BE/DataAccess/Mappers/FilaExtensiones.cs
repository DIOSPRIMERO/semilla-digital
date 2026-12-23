namespace DataAccess.Mappers
{
    // lectura de columnas que pueden venir en NULL
    internal static class FilaExtensiones
    {
        public static bool EsNulo(this Dictionary<string, object> fila, string columna) => fila[columna] is null or DBNull;

        public static string Texto(this Dictionary<string, object> fila, string columna) => fila[columna].ToString()!;

        public static string? TextoONulo(this Dictionary<string, object> fila, string columna)
            => fila.EsNulo(columna) ? null : fila[columna].ToString();

        public static int Entero(this Dictionary<string, object> fila, string columna) => Convert.ToInt32(fila[columna]);

        public static int? EnteroONulo(this Dictionary<string, object> fila, string columna)
            => fila.EsNulo(columna) ? null : Convert.ToInt32(fila[columna]);

        public static decimal Decimal(this Dictionary<string, object> fila, string columna) => Convert.ToDecimal(fila[columna]);

        public static decimal? DecimalONulo(this Dictionary<string, object> fila, string columna)
            => fila.EsNulo(columna) ? null : Convert.ToDecimal(fila[columna]);

        public static bool Bit(this Dictionary<string, object> fila, string columna) => Convert.ToBoolean(fila[columna]);

        public static DateTime FechaUtc(this Dictionary<string, object> fila, string columna)
            => DateTime.SpecifyKind(Convert.ToDateTime(fila[columna]), DateTimeKind.Utc);

        // columnas DATE: sin hora ni zona
        public static DateTime? DiaONulo(this Dictionary<string, object> fila, string columna)
            => fila.EsNulo(columna) ? null : Convert.ToDateTime(fila[columna]).Date;
    }
}
