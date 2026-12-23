using System.Globalization;
using System.Text.Json;
using DTO;

namespace AppLogic
{
    // task 80: consulta Open-Meteo con las coordenadas de la finca (servicio gratuito, sin clave)
    public class ClimaConnector
    {
        // CA2: si el servicio no responde en 10 segundos se corta la consulta
        private static readonly HttpClient _http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };

        private const string UrlClima = "https://api.open-meteo.com/v1/forecast?latitude={0}&longitude={1}&current=temperature_2m,relative_humidity_2m,precipitation,weather_code";
        private const string UrlElevacion = "https://api.open-meteo.com/v1/elevation?latitude={0}&longitude={1}";

        public async Task ConsultarAsync(ConsultaExterna consulta)
        {
            string latitud = consulta.Latitud.ToString(CultureInfo.InvariantCulture);
            string longitud = consulta.Longitud.ToString(CultureInfo.InvariantCulture);

            // las dos consultas van a la vez para no esperar el doble
            var clima = _http.GetStringAsync(string.Format(UrlClima, latitud, longitud));
            var elevacion = _http.GetStringAsync(string.Format(UrlElevacion, latitud, longitud));
            await Task.WhenAll(clima, elevacion);

            using (var json = JsonDocument.Parse(clima.Result))
            {
                var actual = json.RootElement.GetProperty("current");
                consulta.TemperaturaC = actual.GetProperty("temperature_2m").GetDecimal();
                consulta.HumedadPct = (int)actual.GetProperty("relative_humidity_2m").GetDecimal();
                consulta.PrecipitacionMm = actual.GetProperty("precipitation").GetDecimal();
                consulta.Clima = DescribirClima(actual.GetProperty("weather_code").GetInt32());
            }

            using (var json = JsonDocument.Parse(elevacion.Result))
            {
                consulta.ElevacionM = json.RootElement.GetProperty("elevation")[0].GetDecimal();
            }

            consulta.FechaConsulta = DateTime.UtcNow;
        }

        // códigos WMO que devuelve Open-Meteo
        private static string DescribirClima(int codigo)
        {
            if (codigo == 0) return "Despejado";
            if (codigo <= 3) return "Parcialmente nublado";
            if (codigo <= 48) return "Niebla";
            if (codigo <= 57) return "Llovizna";
            if (codigo <= 67) return "Lluvia";
            if (codigo <= 77) return "Nieve";
            if (codigo <= 82) return "Aguaceros";
            return "Tormenta";
        }
    }
}
