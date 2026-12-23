using DataAccess.Dao;
using DataAccess.Mappers;
using DTO;

namespace DataAccess.Crud
{
    public class EvidenciaCrud : CrudFactory
    {
        private readonly EvidenciaMapper _mapper;

        public EvidenciaCrud()
        {
            _mapper = new EvidenciaMapper();
            _sqldao = SqlDao.GetInstance();
        }

        public override void Create(BaseClass dto)
        {
            Registrar((RegistroEvidencias)dto);
        }

        // guarda las fotos y devuelve todas las fotos de esa evaluación
        public List<EvidenciaEvaluacion> Registrar(RegistroEvidencias datos)
        {
            var operation = _mapper.GetCreateStatement(datos);
            var results = _sqldao.ExecuteStoredProcedureWithQuery(operation);
            return Convertir(results);
        }

        public List<EvidenciaEvaluacion> ObtenerPorVersion(int idVersionTecnica, int idCuenta, int idRol)
        {
            var operation = _mapper.GetRetrieveByIdStatement(idVersionTecnica);
            operation.AddIntParam("IdCuenta", idCuenta);
            operation.AddIntParam("IdRol", idRol);
            var results = _sqldao.ExecuteStoredProcedureWithQuery(operation);
            return Convertir(results);
        }

        private List<EvidenciaEvaluacion> Convertir(List<Dictionary<string, object>> results)
        {
            var lista = new List<EvidenciaEvaluacion>();
            foreach (var row in results)
            {
                lista.Add((EvidenciaEvaluacion)_mapper.BuildObject(row));
            }
            return lista;
        }

        public override T RetrieveById<T>(int pId) { throw new NotImplementedException(); }
        public override void Update(BaseClass dto) { throw new NotImplementedException(); }
        public override void Delete(BaseClass dto) { throw new NotImplementedException(); }
        public override List<T> RetrieveAll<T>() { throw new NotImplementedException(); }
    }
}
