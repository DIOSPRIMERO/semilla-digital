using DTO;

namespace AppLogic;

public interface IEvaluacionManager
{
    DictamenEvaluacion RegistrarResolucion(ResolucionEvaluacion datos);
    DictamenEvaluacion? ObtenerResolucion(int idAsignacion, int idCuentaAcceso);
}
