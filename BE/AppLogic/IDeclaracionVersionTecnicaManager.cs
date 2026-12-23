using DTO;

namespace AppLogic;

public interface IDeclaracionVersionTecnicaManager
{
    VersionTecnicaResultado Guardar(int idCuentaIngeniero, VersionTecnicaRequest datos);
    List<VersionTecnicaResultado> Historial(int idCuentaAcceso, int idPropiedad);
}
