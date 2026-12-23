using System.Text.Json.Serialization;

namespace DTO
{
    // usuario en la lista del administrador (SP_OBTENER_USUARIOS); Id = IdCuenta
    // no lleva ClaveHash
    public class UsuarioResumen : BaseClass
    {
        public int IdRol { get; set; }
        public string NombreRol { get; set; } = string.Empty;       // nombre exacto de la tabla Rol
        public string TipoDocumento { get; set; } = string.Empty;   // Cedula, DIMEX o Pasaporte
        public string Identificacion { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string Correo { get; set; } = string.Empty;
        public string Estado { get; set; } = string.Empty;
        public DateTime FechaCreacion { get; set; }                 // UTC
        public int CantidadFincas { get; set; }
        public int VisitasActivas { get; set; }
    }

    // POST api/GestionUsuario: el administrador crea una cuenta activa
    public class SolicitudCreacionUsuario : BaseClass
    {
        [JsonIgnore]
        public int IdCuentaAdministrador { get; set; }

        public int IdRol { get; set; }
        public string TipoDocumento { get; set; } = string.Empty;
        public string Identificacion { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string Correo { get; set; } = string.Empty;
        public string Clave { get; set; } = string.Empty;

        [JsonIgnore]
        public string ClaveHash { get; set; } = string.Empty;
    }

    // PUT api/GestionUsuario/{id}: el rol se cambia con POST api/Rol/Asignar
    public class SolicitudModificacionUsuario : BaseClass
    {
        [JsonIgnore]
        public int IdCuenta { get; set; }

        [JsonIgnore]
        public int IdCuentaAdministrador { get; set; }

        public string TipoDocumento { get; set; } = string.Empty;
        public string Identificacion { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string Correo { get; set; } = string.Empty;
    }

    // resultado de crear, modificar o cambiar el estado
    public class ResultadoUsuario : BaseClass
    {
        public int IdCuenta { get; set; }
        public string Estado { get; set; } = string.Empty;
    }

    // acciones de SP_CAMBIAR_ESTADO_USUARIO
    public static class AccionEstadoUsuario
    {
        public const string Desactivar = "Desactivar";
        public const string Activar = "Activar";
        public const string Aprobar = "Aprobar";
        public const string Rechazar = "Rechazar";
    }
}
