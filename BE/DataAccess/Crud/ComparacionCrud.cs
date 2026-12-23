using DataAccess.Dao;
using DataAccess.Mappers;
using DTO;

namespace DataAccess.Crud
{
    public class ComparacionCrud : CrudFactory
    {
        private readonly ComparacionMapper _mapper;

        public ComparacionCrud()
        {
            _mapper = new ComparacionMapper();
            _sqldao = SqlDao.GetInstance();
        }

        // trae en una fila la declaración y la versión técnica de la visita
        public VersionesEvaluacion ObtenerVersiones(int idAsignacion, int idCuenta, int idRol)
        {
            var operation = _mapper.GetRetrieveByIdStatement(idAsignacion);
            operation.AddIntParam("IdCuentaConsulta", idCuenta);
            operation.AddIntParam("IdRolConsulta", idRol);
            var results = _sqldao.ExecuteStoredProcedureWithQuery(operation);
            return (VersionesEvaluacion)_mapper.BuildObject(results[0]);
        }

        public override void Create(BaseClass dto) { throw new NotImplementedException(); }
        public override T RetrieveById<T>(int pId) { throw new NotImplementedException(); }
        public override void Update(BaseClass dto) { throw new NotImplementedException(); }
        public override void Delete(BaseClass dto) { throw new NotImplementedException(); }
        public override List<T> RetrieveAll<T>() { throw new NotImplementedException(); }
    }
}
