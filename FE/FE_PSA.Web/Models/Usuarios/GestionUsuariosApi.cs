namespace FE_PSA.Web.Models.Usuarios
{
    // formulario de usuario; Id = 0 crea la cuenta y Clave solo se usa al crear
    public record SolicitudGuardarUsuario(int Id, int IdRol, string? TipoDocumento, string? Identificacion,
        string? Nombre, string? Correo, string? Clave);

    // mueve todas las visitas activas de un ingeniero a otro
    public record SolicitudReasignarVisitas(int IdIngeniero, int IdIngenieroNuevo, string? Motivo);

    // GET api/Rol
    public class RolDetalleApi
    {
        public int Id { get; set; }
        public string Etiqueta { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public int CuentasTotales { get; set; }
        public int CuentasActivas { get; set; }
    }

    // GET api/Rol/Permisos
    public class PermisoRolApi
    {
        public string Nombre { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public bool Propietario { get; set; }
        public bool IngenieroForestal { get; set; }
        public bool Administrador { get; set; }
    }

    public record RolesPermisosViewModel(IReadOnlyList<RolDetalleApi> Roles, IReadOnlyList<PermisoRolApi> Permisos);
}
