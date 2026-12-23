using DataAccess.Dao;
using DataAccess.Mappers;
using DTO;

namespace DataAccess.Crud
{
    // reporte financiero por ubicación (solo lectura)
    public class ReporteFinancieroCrud : CrudFactory
    {
        private readonly ReporteFinancieroMapper _mapper;

        public ReporteFinancieroCrud()
        {
            _mapper = new ReporteFinancieroMapper();
            _sqldao = SqlDao.GetInstance();
        }

        public List<MontoPagoUbicacion> ObtenerReporte(int anio, int mes, string? provincia, string? canton, string? distrito)
        {
            var rows = _sqldao.ExecuteStoredProcedureWithQuery(_mapper.GetReporteStatement(anio, mes, provincia, canton, distrito));
            return rows.Select(_mapper.BuildMonto).ToList();
        }

        public List<PeriodoPago> ObtenerPeriodos()
        {
            var rows = _sqldao.ExecuteStoredProcedureWithQuery(_mapper.GetPeriodosStatement());
            return rows.Select(_mapper.BuildPeriodo).ToList();
        }

        // el reporte no crea, modifica ni borra datos
        public override void Create(BaseClass dto) { throw new NotSupportedException(); }
        public override void Update(BaseClass dto) { throw new NotSupportedException(); }
        public override void Delete(BaseClass dto) { throw new NotSupportedException(); }
        public override List<T> RetrieveAll<T>() { throw new NotImplementedException(); }
        public override T RetrieveById<T>(int pId) { throw new NotImplementedException(); }
    }
}
