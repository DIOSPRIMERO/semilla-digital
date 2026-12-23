namespace DTO
{
    // Rol lleva el nombre exacto del rol (RolSistema)
    public class RegistroCuenta
    {
        public string TipoDocumento { get; set; } = string.Empty;
        public string Identificacion { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string Correo { get; set; } = string.Empty;
        public string Rol { get; set; } = string.Empty;
        public string Clave { get; set; } = string.Empty;
        public string ConfirmacionClave { get; set; } = string.Empty;
    }
}
