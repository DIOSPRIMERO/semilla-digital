namespace DTO
{
    // respuesta común del API: result, data y message
    public class ApiResponse
    {
        public string Result { get; set; } = string.Empty;
        public object? Data { get; set; }
        public string Message { get; set; } = string.Empty;
    }
}
