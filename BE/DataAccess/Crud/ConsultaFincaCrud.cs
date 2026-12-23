using DataAccess.Dao;
using DataAccess.Mappers;
using DTO;

namespace DataAccess.Crud
{
    // consultas de fincas y planes (solo lectura)
    public class ConsultaFincaCrud
    {
        private readonly SqlDao _sqldao = SqlDao.GetInstance();
        private readonly ConsultaFincaMapper _mapper = new();

        public List<FincaResumen> Listar(int idCuenta)
            => _sqldao.ExecuteStoredProcedureWithQuery(_mapper.GetListaStatement(idCuenta)).Select(_mapper.BuildResumen).ToList();

        public FincaDetalle ObtenerDetalle(int idCuenta, int idPropiedad)
            => _mapper.BuildDetalle(_sqldao.ExecuteStoredProcedureWithQuery(_mapper.GetDetalleStatement(idCuenta, idPropiedad)).Single());

        public List<PlanPagoResumen> ListarPlanes(int idCuenta)
            => _sqldao.ExecuteStoredProcedureWithQuery(_mapper.GetPlanesStatement(idCuenta)).Select(_mapper.BuildPlanResumen).ToList();
    }
}
