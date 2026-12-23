using DataAccess.Dao;
using DataAccess.Mappers;
using DTO;

namespace DataAccess.Crud
{
    public class CatalogoCrud
    {
        private readonly SqlDao _sqldao = SqlDao.GetInstance();
        private readonly CatalogoMapper _mapper = new();

        public List<CatalogoItem> Listar(bool soloActivos)
            => _sqldao.ExecuteStoredProcedureWithQuery(_mapper.GetListaStatement(soloActivos)).Select(_mapper.BuildItem).ToList();

        public CatalogoItem Guardar(int idCuenta, int? id, SolicitudCatalogoItem solicitud)
            => _mapper.BuildItem(_sqldao.ExecuteStoredProcedureWithQuery(_mapper.GetGuardarStatement(idCuenta, id, solicitud)).Single());

        public CatalogoItem CambiarEstado(int idCuenta, int id, bool activo)
            => _mapper.BuildItem(_sqldao.ExecuteStoredProcedureWithQuery(_mapper.GetEstadoStatement(idCuenta, id, activo)).Single());
    }
}
