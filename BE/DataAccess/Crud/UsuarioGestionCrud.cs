using DataAccess.Dao;
using DataAccess.Mappers;
using DTO;

namespace DataAccess.Crud
{
    // gestión de usuarios del administrador
    public class UsuarioGestionCrud : CrudFactory
    {
        private readonly UsuarioGestionMapper _mapper;

        public UsuarioGestionCrud()
        {
            _mapper = new UsuarioGestionMapper();
            _sqldao = SqlDao.GetInstance();
        }

        public List<UsuarioResumen> ObtenerUsuarios(int? idRol, string? estado, string? busqueda)
        {
            var rows = _sqldao.ExecuteStoredProcedureWithQuery(_mapper.GetObtenerUsuariosStatement(idRol, estado, busqueda));
            return _mapper.BuildObjects(rows).Cast<UsuarioResumen>().ToList();
        }

        public ResultadoUsuario CrearUsuario(SolicitudCreacionUsuario solicitud)
        {
            var rows = _sqldao.ExecuteStoredProcedureWithQuery(_mapper.GetCrearUsuarioStatement(solicitud));
            return _mapper.BuildResultado(rows[0]);
        }

        public ResultadoUsuario ModificarUsuario(SolicitudModificacionUsuario solicitud)
        {
            var rows = _sqldao.ExecuteStoredProcedureWithQuery(_mapper.GetModificarUsuarioStatement(solicitud));
            return _mapper.BuildResultado(rows[0]);
        }

        public ResultadoUsuario CambiarEstado(int idCuenta, string accion, int idCuentaAdministrador)
        {
            var rows = _sqldao.ExecuteStoredProcedureWithQuery(_mapper.GetCambiarEstadoStatement(idCuenta, accion, idCuentaAdministrador));
            return _mapper.BuildResultado(rows[0]);
        }

        public override void Create(BaseClass dto) { CrearUsuario((SolicitudCreacionUsuario)dto); }
        public override void Update(BaseClass dto) { ModificarUsuario((SolicitudModificacionUsuario)dto); }
        public override void Delete(BaseClass dto) { throw new NotImplementedException(); }
        public override List<T> RetrieveAll<T>() { return ObtenerUsuarios(null, null, null).Cast<T>().ToList(); }
        public override T RetrieveById<T>(int pId) { throw new NotImplementedException(); }
    }
}
