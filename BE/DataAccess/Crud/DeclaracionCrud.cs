using DataAccess.Dao;
using DataAccess.Mappers;
using DTO;

namespace DataAccess.Crud
{
    public class DeclaracionCrud : CrudFactory
    {
        private readonly DeclaracionMapper _mapper;

        public DeclaracionCrud()
        {
            _mapper = new DeclaracionMapper();
            _sqldao = SqlDao.GetInstance();
        }

        public override void Create(BaseClass dto)
        {
            Enviar((DeclaracionPropiedad)dto);
        }

        // registra o reenvía la declaración; el SP devuelve una fila con el resultado
        public ResultadoDeclaracion Enviar(DeclaracionPropiedad declaracion)
        {
            var operation = _mapper.GetCreateStatement(declaracion);
            var results = _sqldao.ExecuteStoredProcedureWithQuery(operation);
            return (ResultadoDeclaracion)_mapper.BuildObject(results[0]);
        }

        public List<DeclaracionGuardada> ObtenerDeclaraciones(int idCuentaDueno, int idPropiedad)
        {
            var operacion = _mapper.GetDeclaracionesStatement(idCuentaDueno, idPropiedad);
            return _sqldao.ExecuteStoredProcedureWithQuery(operacion)
                .Select(_mapper.BuildDeclaracionGuardada).ToList();
        }

        public List<PropiedadDueno> ListarPropiedadesDueno(int idCuentaDueno)
        {
            var operacion = _mapper.GetPropiedadesDuenoStatement(idCuentaDueno);
            return _sqldao.ExecuteStoredProcedureWithQuery(operacion)
                .Select(_mapper.BuildPropiedadDueno).ToList();
        }

        // null si la finca todavía no tiene una evaluación resuelta
        public ResultadoEvaluacionDueno? ObtenerResultadoEvaluacion(int idCuentaDueno, int idPropiedad)
        {
            var operacion = _mapper.GetResultadoEvaluacionStatement(idCuentaDueno, idPropiedad);
            var filas = _sqldao.ExecuteStoredProcedureWithQuery(operacion);
            return filas.Count == 0 ? null : _mapper.BuildResultadoEvaluacion(filas[0]);
        }

        public override void Update(BaseClass dto) { throw new NotImplementedException(); }
        public override void Delete(BaseClass dto) { throw new NotImplementedException(); }
        public override List<T> RetrieveAll<T>() { throw new NotImplementedException(); }
        public override T RetrieveById<T>(int pId) { throw new NotImplementedException(); }
    }
}
