using DataAccess.Dao;
using DataAccess.Mappers;
using DTO;

namespace DataAccess.Crud
{
    // consulta de la bitácora (solo lectura)
    public class BitacoraCrud : CrudFactory
    {
        private readonly BitacoraMapper _mapper;

        public BitacoraCrud()
        {
            _mapper = new BitacoraMapper();
            _sqldao = SqlDao.GetInstance();
        }

        public List<RegistroBitacora> ObtenerBitacora(DateTime? desdeUtc, DateTime? hastaUtc, int? idCuenta, string? accion, int maximo)
        {
            var rows = _sqldao.ExecuteStoredProcedureWithQuery(_mapper.GetObtenerBitacoraStatement(desdeUtc, hastaUtc, idCuenta, accion, maximo));
            return _mapper.BuildObjects(rows).Cast<RegistroBitacora>().ToList();
        }

        public FiltrosBitacora ObtenerFiltros()
        {
            var rows = _sqldao.ExecuteStoredProcedureWithQuery(_mapper.GetObtenerFiltrosStatement());
            return _mapper.BuildFiltros(rows);
        }

        // la bitácora no se crea, modifica ni borra desde aquí
        public override void Create(BaseClass dto) { throw new NotSupportedException(); }
        public override void Update(BaseClass dto) { throw new NotSupportedException(); }
        public override void Delete(BaseClass dto) { throw new NotSupportedException(); }
        public override List<T> RetrieveAll<T>() { throw new NotImplementedException(); }
        public override T RetrieveById<T>(int pId) { throw new NotImplementedException(); }
    }
}
