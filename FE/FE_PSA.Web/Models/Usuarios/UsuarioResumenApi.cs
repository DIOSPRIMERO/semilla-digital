namespace FE_PSA.Web.Models.Usuarios
{
    // GET api/GestionUsuario; Id = IdCuenta; la fecha llega en UTC
    public class UsuarioResumenApi
    {
        public int Id { get; set; }
        public int IdRol { get; set; }
        public string NombreRol { get; set; } = string.Empty;
        public string TipoDocumento { get; set; } = string.Empty;
        public string Identificacion { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string Correo { get; set; } = string.Empty;
        public string Estado { get; set; } = string.Empty;
        public DateTime FechaCreacion { get; set; }
        public int CantidadFincas { get; set; }
        public int VisitasActivas { get; set; }
    }
}
