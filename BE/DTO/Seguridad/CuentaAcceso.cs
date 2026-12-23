namespace DTO
{
    // no se manda al navegador porque lleva el hash
    public class CuentaAcceso : BaseClass
    {
        public int IdRol { get; set; }
        public string NombreRol { get; set; } = string.Empty;
        public string TipoDocumento { get; set; } = string.Empty;
        public string Identificacion { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string Correo { get; set; } = string.Empty;
        public string ClaveHash { get; set; } = string.Empty;
        public string Estado { get; set; } = string.Empty;
        public DateTime FechaCreacion { get; set; }
    }
}
