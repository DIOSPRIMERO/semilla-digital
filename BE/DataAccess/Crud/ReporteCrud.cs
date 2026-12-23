using DataAccess.Dao;
using DataAccess.Mappers;
using DTO;

namespace DataAccess.Crud
{
    public class ReporteCrud : CrudFactory
    {
        private readonly ReporteMapper _mapper;

        public ReporteCrud()
        {
            _mapper = new ReporteMapper();
            _sqldao = SqlDao.GetInstance();
        }

        public List<FincaReporte> ObtenerReporteIngeniero(int idCuentaIngeniero, int? mes, int anio)
        {
            var operation = _mapper.GetReporteIngenieroStatement(idCuentaIngeniero, mes, anio);
            var results = _sqldao.ExecuteStoredProcedureWithQuery(operation);

            var lista = new List<FincaReporte>();
            foreach (var row in results)
            {
                lista.Add((FincaReporte)_mapper.BuildObject(row));
            }
            return lista;
        }

        public override void Create(BaseClass dto) { throw new NotImplementedException(); }
        public override T RetrieveById<T>(int pId) { throw new NotImplementedException(); }
        public override void Update(BaseClass dto) { throw new NotImplementedException(); }
        public override void Delete(BaseClass dto) { throw new NotImplementedException(); }
        public override List<T> RetrieveAll<T>() { throw new NotImplementedException(); }
    }
}
