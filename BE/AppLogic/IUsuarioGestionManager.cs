using DTO;

namespace AppLogic
{
    public interface IUsuarioGestionManager
    {
        List<UsuarioResumen> ObtenerUsuarios(int? idRol, string? estado, string? busqueda);
        ResultadoUsuario CrearUsuario(SolicitudCreacionUsuario solicitud);
        ResultadoUsuario ModificarUsuario(SolicitudModificacionUsuario solicitud);
        ResultadoUsuario CambiarEstado(int idCuenta, string accion, int idCuentaAdministrador);
    }
}
