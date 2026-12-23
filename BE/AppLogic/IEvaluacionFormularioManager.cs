using DTO;

namespace AppLogic
{
    public interface IEvaluacionFormularioManager
    {
        EvaluacionAsignacion Obtener(int idAsignacion, int idCuentaAcceso);
        VersionTecnicaResultado Guardar(int idAsignacion, int idCuentaIngeniero, SolicitudEvaluacionFormulario solicitud);
    }
}
