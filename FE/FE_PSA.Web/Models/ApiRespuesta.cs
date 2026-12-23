using System.Text.Json.Serialization;

namespace FE_PSA.Web.Models
{
    // misma forma que ApiResponse del API: result, data y message
    public class ApiRespuesta<T>
    {
        public string Result { get; set; } = string.Empty;
        public T? Data { get; set; }
        public string Message { get; set; } = string.Empty;

        [JsonIgnore]
        public bool EsOk => Result == "ok";

        public static ApiRespuesta<T> Error(string mensaje) => new() { Result = "error", Message = mensaje };
    }
}
