using DTO;

namespace AppLogic
{
    public interface IDeclaracionManager
    {
        ResultadoDeclaracion EnviarDeclaracion(DeclaracionPropiedad datos);
        List<DeclaracionGuardada> ObtenerDeclaraciones(int idCuentaDueno, int idPropiedad);
        List<PropiedadDueno> ListarPropiedadesDueno(int idCuentaDueno);
        ResultadoEvaluacionDueno? ObtenerResultadoEvaluacion(int idCuentaDueno, int idPropiedad);
    }
}
