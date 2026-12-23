using DataAccess.Dao;
using DataAccess.Mappers;
using DTO;

namespace DataAccess.Crud
{
    public class ConsultaExternaCrud : CrudFactory
    {
        private readonly ConsultaExternaMapper _mapper;

        public ConsultaExternaCrud()
        {
            _mapper = new ConsultaExternaMapper();
            _sqldao = SqlDao.GetInstance();
        }

        public ConsultaExterna ObtenerCoordenadas(int idPropiedad)
        {
            var results = _sqldao.ExecuteStoredProcedureWithQuery(_mapper.GetCoordenadasStatement(idPropiedad));
            return (ConsultaExterna)_mapper.BuildObject(results[0]);
        }

        public override void Create(BaseClass dto) { throw new NotImplementedException(); }
        public override T RetrieveById<T>(int pId) { throw new NotImplementedException(); }
        public override void Update(BaseClass dto) { throw new NotImplementedException(); }
        public override void Delete(BaseClass dto) { throw new NotImplementedException(); }
        public override List<T> RetrieveAll<T>() { throw new NotImplementedException(); }
    }
}
