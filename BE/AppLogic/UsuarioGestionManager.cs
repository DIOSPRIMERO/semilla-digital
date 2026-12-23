using DataAccess.Crud;
using DTO;
using Microsoft.Data.SqlClient;

namespace AppLogic
{
    // gestión de usuarios del administrador: consultar, crear, modificar y cambiar el estado
    // las reglas y la concurrencia las garantizan los SP; aquí se validan los datos
    // de entrada y se traducen los errores 520xx a mensajes para el usuario
    public class UsuarioGestionManager : IUsuarioGestionManager
    {
        // largos máximos de las columnas de CuentaAcceso
        private const int LargoIdentificacion = 30;
        private const int LargoNombre = 150;
        private const int LargoBusqueda = 254;

        private static readonly string[] Estados =
        {
            EstadoCuenta.PendienteVerificacion,
            EstadoCuenta.PendienteAprobacion,
            EstadoCuenta.Activa,
            EstadoCuenta.Inactiva
        };

        private static readonly string[] Acciones =
        {
            AccionEstadoUsuario.Desactivar,
            AccionEstadoUsuario.Activar,
            AccionEstadoUsuario.Aprobar,
            AccionEstadoUsuario.Rechazar
        };

        public List<UsuarioResumen> ObtenerUsuarios(int? idRol, string? estado, string? busqueda)
        {
            if (idRol.HasValue && idRol.Value <= 0)
                throw new Exception("Seleccione un rol válido.");

            estado = string.IsNullOrWhiteSpace(estado) ? null : estado.Trim();
            if (estado != null && !Estados.Contains(estado))
                throw new Exception("Seleccione un estado válido.");

            busqueda = string.IsNullOrWhiteSpace(busqueda) ? null : busqueda.Trim();
            if (busqueda != null && busqueda.Length > LargoBusqueda)
                throw new Exception($"La búsqueda no puede superar {LargoBusqueda} caracteres.");

            return Ejecutar(() => new UsuarioGestionCrud().ObtenerUsuarios(idRol, estado, busqueda));
        }

        public ResultadoUsuario CrearUsuario(SolicitudCreacionUsuario solicitud)
        {
            if (solicitud == null)
                throw new Exception("Debe enviar los datos del usuario.");
            if (solicitud.IdCuentaAdministrador <= 0)
                throw new Exception("Se requiere la cuenta del administrador.");
            if (solicitud.IdRol <= 0)
                throw new Exception("Seleccione el rol.");

            var datos = NormalizarDatos(solicitud.TipoDocumento, solicitud.Identificacion, solicitud.Nombre, solicitud.Correo);
            solicitud.Identificacion = datos.Identificacion;
            solicitud.Nombre = datos.Nombre;
            solicitud.Correo = datos.Correo;

            if (!CuentaAccesoManager.CumplePoliticaClave(solicitud.Clave))
                throw new Exception(CuentaAccesoManager.MensajePoliticaClave);
            solicitud.ClaveHash = HashSeguridad.GenerarClave(solicitud.Clave);

            return Ejecutar(() => new UsuarioGestionCrud().CrearUsuario(solicitud));
        }

        public ResultadoUsuario ModificarUsuario(SolicitudModificacionUsuario solicitud)
        {
            if (solicitud == null)
                throw new Exception("Debe enviar los datos del usuario.");
            if (solicitud.IdCuentaAdministrador <= 0)
                throw new Exception("Se requiere la cuenta del administrador.");
            if (solicitud.IdCuenta <= 0)
                throw new Exception("Indique el usuario que desea modificar.");

            var datos = NormalizarDatos(solicitud.TipoDocumento, solicitud.Identificacion, solicitud.Nombre, solicitud.Correo);
            solicitud.Identificacion = datos.Identificacion;
            solicitud.Nombre = datos.Nombre;
            solicitud.Correo = datos.Correo;

            return Ejecutar(() => new UsuarioGestionCrud().ModificarUsuario(solicitud));
        }

        public ResultadoUsuario CambiarEstado(int idCuenta, string accion, int idCuentaAdministrador)
        {
            if (idCuentaAdministrador <= 0)
                throw new Exception("Se requiere la cuenta del administrador.");
            if (idCuenta <= 0)
                throw new Exception("Indique el usuario.");
            if (!Acciones.Contains(accion))
                throw new Exception("La acción no es válida.");

            return Ejecutar(() => new UsuarioGestionCrud().CambiarEstado(idCuenta, accion, idCuentaAdministrador));
        }

        #region Validaciones

        // mismas reglas de documento que el registro de cuentas
        private static (string Identificacion, string Nombre, string Correo) NormalizarDatos(
            string? tipoDocumento, string? identificacion, string? nombre, string? correo)
        {
            if (!CuentaAccesoManager.EsTipoDocumentoValido(tipoDocumento))
                throw new Exception(CuentaAccesoManager.MensajeTipoDocumentoInvalido);

            string identificacionNormalizada = CuentaAccesoManager.NormalizarIdentificacion(identificacion);
            if (identificacionNormalizada.Length == 0 || identificacionNormalizada.Length > LargoIdentificacion)
                throw new Exception($"Ingrese la identificación (máximo {LargoIdentificacion} caracteres).");
            if (!CuentaAccesoManager.CumpleFormatoDocumento(tipoDocumento!, identificacionNormalizada))
                throw new Exception(CuentaAccesoManager.MensajeFormatoDocumento(tipoDocumento!));

            string nombreNormalizado = (nombre ?? string.Empty).Trim();
            if (nombreNormalizado.Length == 0 || nombreNormalizado.Length > LargoNombre)
                throw new Exception($"Ingrese el nombre completo (máximo {LargoNombre} caracteres).");

            string correoNormalizado = CuentaAccesoManager.NormalizarCorreo(correo);
            if (!CuentaAccesoManager.EsCorreoValido(correoNormalizado))
                throw new Exception("Ingrese un correo válido.");

            return (identificacionNormalizada, nombreNormalizado, correoNormalizado);
        }

        #endregion

        #region Errores

        private static T Ejecutar<T>(Func<T> operacion)
        {
            try
            {
                return operacion();
            }
            catch (SqlException ex) when (ex.Number >= 52001 && ex.Number <= 52013)
            {
                throw new Exception(TraducirError(ex));
            }
        }

        // los THROW 520xx de Database/StoredProcedures/SP_gestion_usuarios.sql
        private static string TraducirError(SqlException ex)
        {
            return ex.Number switch
            {
                52001 => "Su cuenta debe estar activa y tener el rol Administrador.",
                52002 => "El rol seleccionado no existe.",
                52003 => "Ya existe una cuenta con ese correo.",
                52004 => "Ya existe una cuenta con esa identificación.",
                52005 => "El usuario no existe.",
                52006 => "No puede cambiar el estado de su propia cuenta.",
                52007 => "El ingeniero tiene visitas activas. Reasígnelas antes de desactivar su cuenta.",
                52008 => "El estado actual del usuario no permite esta acción. Actualice la lista.",
                52009 => "Solo se pueden aprobar cuentas de ingeniero forestal.",
                52010 => "La acción no es válida.",
                52011 => "Faltan datos obligatorios en la solicitud.",
                52013 => CuentaAccesoManager.MensajeTipoDocumentoInvalido,
                _ => "No se pudo completar la operación. Intente de nuevo."
            };
        }

        #endregion
    }
}
