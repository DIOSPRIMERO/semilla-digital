using DataAccess.Dao;
using DataAccess.Mappers;
using DTO;

namespace DataAccess.Crud
{
    // roles del sistema y asignación de rol a una cuenta
    public class RolCrud : CrudFactory
    {
        private readonly RolMapper _mapper;

        public RolCrud()
        {
            _mapper = new RolMapper();
            _sqldao = SqlDao.GetInstance();
        }

        public List<RolDetalle> ObtenerRoles()
        {
            var rows = _sqldao.ExecuteStoredProcedureWithQuery(_mapper.GetObtenerRolesStatement());
            return _mapper.BuildObjects(rows).Cast<RolDetalle>().ToList();
        }

        public List<PermisoRol> ObtenerMatrizPermisos()
        {
            return _sqldao.ExecuteStoredProcedureWithQuery(_mapper.GetMatrizPermisosStatement())
                .Select(_mapper.BuildPermiso).ToList();
        }

        public ResultadoAsignacionRol AsignarRol(SolicitudAsignacionRol solicitud)
        {
            var rows = _sqldao.ExecuteStoredProcedureWithQuery(_mapper.GetAsignarRolStatement(solicitud));
            return _mapper.BuildResultado(rows[0]);
        }

        // el SP siempre responde con un error que explica por qué no se elimina
        public void EliminarRol(int idRol, int idCuentaAdministrador)
        {
            _sqldao.ExecuteStoredProcedure(_mapper.GetEliminarRolStatement(idRol, idCuentaAdministrador));
        }

        public override void Create(BaseClass dto) { throw new NotImplementedException(); }
        public override void Update(BaseClass dto) { AsignarRol((SolicitudAsignacionRol)dto); }
        public override void Delete(BaseClass dto) { throw new NotImplementedException(); }
        public override List<T> RetrieveAll<T>() { return ObtenerRoles().Cast<T>().ToList(); }
        public override T RetrieveById<T>(int pId) { throw new NotImplementedException(); }
    }
}
