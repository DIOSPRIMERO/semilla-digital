using DataAccess.Dao;
using DataAccess.Mappers.Interfaces;
using DTO;

namespace DataAccess.Mappers
{
    // operaciones y lecturas de los SP de usuarios (Database/StoredProcedures/SP_gestion_usuarios.sql)
    public class UsuarioGestionMapper : IObjectMapper
    {
        #region Operaciones

        public SqlOperation GetObtenerUsuariosStatement(int? idRol, string? estado, string? busqueda)
        {
            var operation = new SqlOperation { ProcedureName = "SP_OBTENER_USUARIOS" };
            // los filtros vacíos se omiten: el procedimiento usa NULL por defecto
            if (idRol.HasValue) operation.AddIntParam("IdRol", idRol.Value);
            if (!string.IsNullOrWhiteSpace(estado)) operation.AddVarcharParam("Estado", estado);
            if (!string.IsNullOrWhiteSpace(busqueda)) operation.AddVarcharParam("Busqueda", busqueda);
            return operation;
        }

        public SqlOperation GetCrearUsuarioStatement(SolicitudCreacionUsuario solicitud)
        {
            var operation = new SqlOperation { ProcedureName = "SP_CREAR_USUARIO" };
            operation.AddIntParam("IdRol", solicitud.IdRol);
            operation.AddVarcharParam("TipoDocumento", solicitud.TipoDocumento);
            operation.AddVarcharParam("Identificacion", solicitud.Identificacion);
            operation.AddVarcharParam("Nombre", solicitud.Nombre);
            operation.AddVarcharParam("Correo", solicitud.Correo);
            operation.AddVarcharParam("ClaveHash", solicitud.ClaveHash);
            operation.AddIntParam("IdCuentaAdministrador", solicitud.IdCuentaAdministrador);
            return operation;
        }

        public SqlOperation GetModificarUsuarioStatement(SolicitudModificacionUsuario solicitud)
        {
            var operation = new SqlOperation { ProcedureName = "SP_MODIFICAR_USUARIO" };
            operation.AddIntParam("IdCuenta", solicitud.IdCuenta);
            operation.AddVarcharParam("TipoDocumento", solicitud.TipoDocumento);
            operation.AddVarcharParam("Identificacion", solicitud.Identificacion);
            operation.AddVarcharParam("Nombre", solicitud.Nombre);
            operation.AddVarcharParam("Correo", solicitud.Correo);
            operation.AddIntParam("IdCuentaAdministrador", solicitud.IdCuentaAdministrador);
            return operation;
        }

        public SqlOperation GetCambiarEstadoStatement(int idCuenta, string accion, int idCuentaAdministrador)
        {
            var operation = new SqlOperation { ProcedureName = "SP_CAMBIAR_ESTADO_USUARIO" };
            operation.AddIntParam("IdCuenta", idCuenta);
            operation.AddVarcharParam("Accion", accion);
            operation.AddIntParam("IdCuentaAdministrador", idCuentaAdministrador);
            return operation;
        }

        #endregion

        #region Lecturas

        public BaseClass BuildObject(Dictionary<string, object> row)
        {
            return new UsuarioResumen
            {
                Id = Convert.ToInt32(row["IdCuenta"]),
                IdRol = Convert.ToInt32(row["IdRol"]),
                NombreRol = row["NombreRol"].ToString()!,
                TipoDocumento = row["TipoDocumento"].ToString()!,
                Identificacion = row["Identificacion"].ToString()!,
                Nombre = row["Nombre"].ToString()!,
                Correo = row["Correo"].ToString()!,
                Estado = row["Estado"].ToString()!,
                // la base guarda las fechas en UTC; se marcan así para que el JSON salga con "Z"
                FechaCreacion = DateTime.SpecifyKind((DateTime)row["FechaCreacion"], DateTimeKind.Utc),
                CantidadFincas = Convert.ToInt32(row["CantidadFincas"]),
                VisitasActivas = Convert.ToInt32(row["VisitasActivas"])
            };
        }

        public List<BaseClass> BuildObjects(List<Dictionary<string, object>> rows)
        {
            return rows.Select(BuildObject).ToList();
        }

        public ResultadoUsuario BuildResultado(Dictionary<string, object> row)
        {
            return new ResultadoUsuario
            {
                IdCuenta = Convert.ToInt32(row["IdCuenta"]),
                Estado = row["Estado"].ToString()!
            };
        }

        #endregion
    }
}
