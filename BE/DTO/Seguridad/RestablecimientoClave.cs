namespace DTO
{
    // correo, código y contraseña nueva para recuperar el acceso
    public class RestablecimientoClave
    {
        public string Correo { get; set; } = string.Empty;
        public string Codigo { get; set; } = string.Empty;
        public string ClaveNueva { get; set; } = string.Empty;
        public string ConfirmacionClave { get; set; } = string.Empty;
    }
}
