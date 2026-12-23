using DataAccess.Crud;
using DTO;
using Microsoft.Data.SqlClient;

namespace AppLogic
{
    // gestión de roles: los tres roles son fijos y no se crean ni se eliminan
    // las reglas y la concurrencia las garantizan los SP; aquí se validan los datos
    // de entrada y se traducen los errores 519xx a mensajes para el usuario
    public class RolManager : IRolManager
    {
        public List<RolDetalle> ObtenerRoles()
        {
            var roles = Ejecutar(() => new RolCrud().ObtenerRoles());
            foreach (var rol in roles)
                rol.Etiqueta = Etiqueta(rol.Nombre);
            return roles;
        }

        // permisos de cada rol; son fijos, el API los valida con RequireRole
        public List<PermisoRol> ObtenerMatrizPermisos()
        {
            return new RolCrud().ObtenerMatrizPermisos();
        }

        public ResultadoAsignacionRol AsignarRol(SolicitudAsignacionRol solicitud)
        {
            if (solicitud == null)
                throw new Exception("Debe enviar la cuenta y el rol.");
            if (solicitud.IdCuentaAdministrador <= 0)
                throw new Exception("Se requiere la cuenta del administrador.");
            if (solicitud.IdCuenta <= 0)
                throw new Exception("Seleccione la cuenta.");
            if (solicitud.IdRol <= 0)
                throw new Exception("Seleccione el rol.");

            return Ejecutar(() => new RolCrud().AsignarRol(solicitud));
        }

        public void EliminarRol(int idRol, int idCuentaAdministrador)
        {
            if (idRol <= 0)
                throw new Exception("Indique el rol.");
            if (idCuentaAdministrador <= 0)
                throw new Exception("Se requiere la cuenta del administrador.");

            Ejecutar(() =>
            {
                new RolCrud().EliminarRol(idRol, idCuentaAdministrador);
                return true;
            });
        }

        // nombre para mostrar; la tabla guarda el nombre sin espacios ni tildes
        public static string Etiqueta(string nombre)
        {
            return nombre switch
            {
                RolSistema.Propietario => "Propietario",
                RolSistema.IngenieroForestal => "Ingeniero forestal",
                RolSistema.Administrador => "Administrador",
                _ => nombre
            };
        }

        #region Errores

        private static T Ejecutar<T>(Func<T> operacion)
        {
            try
            {
                return operacion();
            }
            catch (SqlException ex) when (ex.Number >= 51901 && ex.Number <= 51911)
            {
                throw new Exception(TraducirError(ex));
            }
        }

        // los THROW 519xx de Database/StoredProcedures/SP_gestion_roles.sql
        private static string TraducirError(SqlException ex)
        {
            return ex.Number switch
            {
                51901 => "Su cuenta debe estar activa y tener el rol Administrador.",
                51902 => "El rol seleccionado no existe.",
                51903 => "La cuenta seleccionada no existe.",
                51904 => "No puede cambiar el rol de su propia cuenta.",
                51905 => "La cuenta ya tiene ese rol.",
                51906 => "El ingeniero tiene visitas activas. Reasígnelas antes de cambiar su rol.",
                51907 => "El propietario tiene fincas registradas, por lo que no se puede cambiar su rol.",
                51908 => "El rol tiene usuarios asignados, por lo que no se puede eliminar.",
                51909 => "Los roles del sistema no se pueden eliminar.",
                51910 => "Faltan datos obligatorios en la solicitud.",
                _ => "No se pudo completar la operación. Intente de nuevo."
            };
        }

        #endregion
    }
}
