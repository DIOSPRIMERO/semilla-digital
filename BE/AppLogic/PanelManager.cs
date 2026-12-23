using DataAccess.Crud;
using DTO;

namespace AppLogic
{
    public interface IPanelManager
    {
        PanelAdministrador ObtenerAdministrador(int idCuenta);
        PanelIngeniero ObtenerIngeniero(int idCuenta);
        PanelDueno ObtenerDueno(int idCuenta);
    }

    // totales del panel de inicio; el SP valida que la cuenta tenga el rol
    public class PanelManager : IPanelManager
    {
        public PanelAdministrador ObtenerAdministrador(int idCuenta)
            => ErroresConsulta.Ejecutar(() => new PanelCrud().ObtenerAdministrador(idCuenta));

        public PanelIngeniero ObtenerIngeniero(int idCuenta)
            => ErroresConsulta.Ejecutar(() => new PanelCrud().ObtenerIngeniero(idCuenta));

        public PanelDueno ObtenerDueno(int idCuenta)
            => ErroresConsulta.Ejecutar(() => new PanelCrud().ObtenerDueno(idCuenta));
    }
}
