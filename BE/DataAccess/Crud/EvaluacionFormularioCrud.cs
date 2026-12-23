using DataAccess.Dao;
using DataAccess.Mappers;
using DTO;

namespace DataAccess.Crud
{
    // formulario de evaluación técnica: consultar y guardar
    public class EvaluacionFormularioCrud : CrudFactory
    {
        private readonly EvaluacionFormularioMapper _mapper;

        public EvaluacionFormularioCrud()
        {
            _mapper = new EvaluacionFormularioMapper();
            _sqldao = SqlDao.GetInstance();
        }

        // null si el procedimiento no devuelve la fila
        public EvaluacionAsignacion? Obtener(int idAsignacion, int idCuentaAcceso)
        {
            var rows = _sqldao.ExecuteStoredProcedureWithQuery(_mapper.GetObtenerStatement(idAsignacion, idCuentaAcceso));
            return rows.Count == 0 ? null : (EvaluacionAsignacion)_mapper.BuildObject(rows[0]);
        }

        public VersionTecnicaResultado Guardar(int idCuentaIngeniero, VersionTecnicaRequest datos)
        {
            var rows = _sqldao.ExecuteStoredProcedureWithQuery(_mapper.GetGuardarStatement(idCuentaIngeniero, datos));
            return (VersionTecnicaResultado)new DeclaracionVersionTecnicaMapper().BuildObject(rows[0]);
        }

        public override void Create(BaseClass dto) { throw new NotImplementedException(); }
        public override void Update(BaseClass dto) { throw new NotImplementedException(); }
        public override void Delete(BaseClass dto) { throw new NotImplementedException(); }
        public override List<T> RetrieveAll<T>() { throw new NotImplementedException(); }
        public override T RetrieveById<T>(int pId) { throw new NotImplementedException(); }
    }
}
