using System.Text.Json.Serialization;

namespace DTO
{
    // rol con la cantidad de cuentas (SP_OBTENER_ROLES_SISTEMA); Id = IdRol
    public class RolDetalle : BaseClass
    {
        public string Nombre { get; set; } = string.Empty;          // nombre exacto de la tabla Rol
        public string Etiqueta { get; set; } = string.Empty;        // nombre para mostrar
        public string? Descripcion { get; set; }
        public int CuentasTotales { get; set; }
        public int CuentasActivas { get; set; }
        public bool EsRolSistema { get; set; }
    }

    // POST api/Rol/Asignar: el administrador cambia el rol de una cuenta
    public class SolicitudAsignacionRol : BaseClass
    {
        [JsonIgnore]
        public int IdCuentaAdministrador { get; set; }

        public int IdCuenta { get; set; }
        public int IdRol { get; set; }
    }

    // resultado de SP_ASIGNAR_ROL_CUENTA
    public class ResultadoAsignacionRol : BaseClass
    {
        public int IdCuenta { get; set; }
        public int IdRolAnterior { get; set; }
        public string RolAnterior { get; set; } = string.Empty;
        public int IdRol { get; set; }
        public string Rol { get; set; } = string.Empty;
    }
}
