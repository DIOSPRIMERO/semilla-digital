using DataAccess.Dao;
using DataAccess.Mappers.Interfaces;
using DTO;

namespace DataAccess.Mappers
{
    // operaciones y lecturas de los SP de roles (Database/StoredProcedures/SP_gestion_roles.sql)
    public class RolMapper : IObjectMapper
    {
        #region Operaciones

        public SqlOperation GetObtenerRolesStatement()
        {
            return new SqlOperation { ProcedureName = "SP_OBTENER_ROLES_SISTEMA" };
        }

        public SqlOperation GetMatrizPermisosStatement()
        {
            return new SqlOperation { ProcedureName = "SP_OBTENER_MATRIZ_PERMISOS" };
        }

        public SqlOperation GetAsignarRolStatement(SolicitudAsignacionRol solicitud)
        {
            var operation = new SqlOperation { ProcedureName = "SP_ASIGNAR_ROL_CUENTA" };
            operation.AddIntParam("IdCuenta", solicitud.IdCuenta);
            operation.AddIntParam("IdRol", solicitud.IdRol);
            operation.AddIntParam("IdCuentaAdministrador", solicitud.IdCuentaAdministrador);
            return operation;
        }

        public SqlOperation GetEliminarRolStatement(int idRol, int idCuentaAdministrador)
        {
            var operation = new SqlOperation { ProcedureName = "SP_ELIMINAR_ROL" };
            operation.AddIntParam("IdRol", idRol);
            operation.AddIntParam("IdCuentaAdministrador", idCuentaAdministrador);
            return operation;
        }

        #endregion

        #region Lecturas

        public BaseClass BuildObject(Dictionary<string, object> row)
        {
            return new RolDetalle
            {
                Id = Convert.ToInt32(row["IdRol"]),
                Nombre = row["Nombre"].ToString()!,
                Descripcion = row["Descripcion"] == DBNull.Value ? null : row["Descripcion"].ToString(),
                CuentasTotales = Convert.ToInt32(row["CuentasTotales"]),
                CuentasActivas = Convert.ToInt32(row["CuentasActivas"]),
                EsRolSistema = Convert.ToBoolean(row["EsRolSistema"])
            };
        }

        public List<BaseClass> BuildObjects(List<Dictionary<string, object>> rows)
        {
            return rows.Select(BuildObject).ToList();
        }

        public PermisoRol BuildPermiso(Dictionary<string, object> row)
        {
            return new PermisoRol
            {
                Id = row.Entero("Id"),
                Nombre = row.Texto("Nombre"),
                Descripcion = row.TextoONulo("Descripcion"),
                Propietario = row.Bit("Propietario"),
                IngenieroForestal = row.Bit("IngenieroForestal"),
                Administrador = row.Bit("Administrador")
            };
        }

        public ResultadoAsignacionRol BuildResultado(Dictionary<string, object> row)
        {
            return new ResultadoAsignacionRol
            {
                IdCuenta = Convert.ToInt32(row["IdCuenta"]),
                IdRolAnterior = Convert.ToInt32(row["IdRolAnterior"]),
                RolAnterior = row["RolAnterior"].ToString()!,
                IdRol = Convert.ToInt32(row["IdRol"]),
                Rol = row["Rol"].ToString()!
            };
        }

        #endregion
    }
}
