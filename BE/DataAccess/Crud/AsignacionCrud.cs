using DataAccess.Dao;
using DataAccess.Mappers;
using DTO;

namespace DataAccess.Crud
{
    // cola de evaluación y asignaciones de visitas
    public class AsignacionCrud : CrudFactory
    {
        private readonly AsignacionMapper _mapper;

        public AsignacionCrud()
        {
            _mapper = new AsignacionMapper();
            _sqldao = SqlDao.GetInstance();
        }

        public List<PropiedadCola> ObtenerCola(string? provincia, string? canton, string? distrito)
        {
            var rows = _sqldao.ExecuteStoredProcedureWithQuery(_mapper.GetColaStatement(provincia, canton, distrito));
            return rows.Select(_mapper.BuildPropiedadCola).ToList();
        }

        public ResultadoAsignacion Tomar(int idPropiedad, int idCuentaIngeniero)
        {
            var rows = _sqldao.ExecuteStoredProcedureWithQuery(_mapper.GetTomarStatement(idPropiedad, idCuentaIngeniero));
            if (rows.Count != 1) throw new InvalidOperationException("El procedimiento debe devolver una sola asignacion.");
            return _mapper.BuildResultado(rows[0]);
        }

        public ResultadoAsignacion Asignar(SolicitudAsignacion solicitud)
        {
            var rows = _sqldao.ExecuteStoredProcedureWithQuery(_mapper.GetAsignarStatement(solicitud));
            return _mapper.BuildResultado(rows[0]);
        }

        public List<AsignacionIngeniero> ObtenerAsignacionesIngeniero(int idCuentaIngeniero, bool soloActivas)
        {
            var rows = _sqldao.ExecuteStoredProcedureWithQuery(_mapper.GetAsignacionesIngenieroStatement(idCuentaIngeniero, soloActivas));
            return _mapper.BuildObjects(rows).Cast<AsignacionIngeniero>().ToList();
        }

        public ResultadoAsignacion Responder(RespuestaAsignacion respuesta)
        {
            var rows = _sqldao.ExecuteStoredProcedureWithQuery(_mapper.GetResponderStatement(respuesta));
            return _mapper.BuildResultado(rows[0]);
        }

        public ResultadoAsignacion Reasignar(SolicitudReasignacion solicitud)
        {
            var rows = _sqldao.ExecuteStoredProcedureWithQuery(_mapper.GetReasignarStatement(solicitud));
            return _mapper.BuildResultado(rows[0]);
        }

        public List<AsignacionActiva> ObtenerAsignacionesActivas()
        {
            var rows = _sqldao.ExecuteStoredProcedureWithQuery(_mapper.GetAsignacionesActivasStatement());
            return rows.Select(_mapper.BuildAsignacionActiva).ToList();
        }

        public List<IngenieroActivo> ObtenerIngenierosActivos()
        {
            var rows = _sqldao.ExecuteStoredProcedureWithQuery(_mapper.GetIngenierosActivosStatement());
            return rows.Select(_mapper.BuildIngenieroActivo).ToList();
        }

        public override void Create(BaseClass dto) { Asignar((SolicitudAsignacion)dto); }
        public override void Update(BaseClass dto) { throw new NotImplementedException(); }
        public override void Delete(BaseClass dto) { throw new NotImplementedException(); }
        public override List<T> RetrieveAll<T>() { throw new NotImplementedException(); }
        public override T RetrieveById<T>(int pId) { throw new NotImplementedException(); }
    }
}
