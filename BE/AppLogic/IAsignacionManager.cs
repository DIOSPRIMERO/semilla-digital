using DTO;

namespace AppLogic
{
    public interface IAsignacionManager
    {
        List<PropiedadCola> ObtenerCola(string? provincia, string? canton, string? distrito);
        ResultadoAsignacion TomarPropiedad(int idPropiedad, int idCuentaIngeniero);
        ResultadoAsignacion AsignarPropiedad(SolicitudAsignacion solicitud);
        List<AsignacionIngeniero> ObtenerAsignacionesIngeniero(int idCuentaIngeniero, bool soloActivas);
        ResultadoAsignacion ResponderAsignacion(RespuestaAsignacion respuesta);
        ResultadoAsignacion ReasignarPropiedad(SolicitudReasignacion solicitud);
        List<AsignacionActiva> ObtenerAsignacionesActivas();
        List<IngenieroActivo> ObtenerIngenierosActivos();
    }
}
