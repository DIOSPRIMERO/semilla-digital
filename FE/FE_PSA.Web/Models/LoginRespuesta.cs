namespace FE_PSA.Web.Models
{
    public class LoginRespuesta
    {
        public int Id { get; set; }
        public int RolId { get; set; }
        public string Email { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string Apellidos { get; set; } = string.Empty;
        public string Estado { get; set; } = string.Empty;
        public string Token { get; set; } = string.Empty;
    }
}