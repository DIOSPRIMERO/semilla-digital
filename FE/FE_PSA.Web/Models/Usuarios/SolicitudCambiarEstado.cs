namespace FE_PSA.Web.Models.Usuarios
{
    // cuerpo del POST /Usuarios/CambiarEstado; Accion: Desactivar, Activar, Aprobar o Rechazar
    public class SolicitudCambiarEstado
    {
        public int Id { get; set; }
        public string Accion { get; set; } = string.Empty;
    }
}
