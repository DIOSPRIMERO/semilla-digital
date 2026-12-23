using DataAccess.Dao;
using DataAccess.Mappers;
using DTO;

namespace DataAccess.Crud
{
    // panel de inicio (solo lectura)
    public class PanelCrud
    {
        private readonly SqlDao _sqldao = SqlDao.GetInstance();
        private readonly PanelMapper _mapper = new();

        public PanelAdministrador ObtenerAdministrador(int idCuenta)
            => _mapper.BuildAdministrador(Consultar("SP_OBTENER_PANEL_ADMINISTRADOR", idCuenta));

        public PanelIngeniero ObtenerIngeniero(int idCuenta)
            => _mapper.BuildIngeniero(Consultar("SP_OBTENER_PANEL_INGENIERO", idCuenta));

        public PanelDueno ObtenerDueno(int idCuenta)
            => _mapper.BuildDueno(Consultar("SP_OBTENER_PANEL_DUENO", idCuenta));

        private Dictionary<string, object> Consultar(string procedimiento, int idCuenta)
            => _sqldao.ExecuteStoredProcedureWithQuery(_mapper.GetPanelStatement(procedimiento, idCuenta)).Single();
    }
}
