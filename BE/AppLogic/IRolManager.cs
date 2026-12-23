using DTO;

namespace AppLogic
{
    public interface IRolManager
    {
        List<RolDetalle> ObtenerRoles();
        List<PermisoRol> ObtenerMatrizPermisos();
        ResultadoAsignacionRol AsignarRol(SolicitudAsignacionRol solicitud);
        void EliminarRol(int idRol, int idCuentaAdministrador);
    }
}
