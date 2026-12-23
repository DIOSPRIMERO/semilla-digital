namespace DTO
{
    // registro de la bitácora (SP_OBTENER_BITACORA); Id = Id de RegistroAuditoria
    public class RegistroBitacora : BaseClass
    {
        public DateTime FechaHora { get; set; }                     // UTC
        public int IdCuentaAcceso { get; set; }
        public string NombreUsuario { get; set; } = string.Empty;
        public int IdRol { get; set; }
        public string NombreRol { get; set; } = string.Empty;       // nombre exacto de la tabla Rol
        public string Accion { get; set; } = string.Empty;
        public string TipoEntidadAfectada { get; set; } = string.Empty;
        public int? IdentificadorAfectado { get; set; }
        public int? IdPropiedad { get; set; }                       // finca afectada, si se puede saber
        public string? NombreCuentaAfectada { get; set; }           // cuando la entidad es una cuenta
        public string? ValorAnterior { get; set; }
        public string? ValorNuevo { get; set; }
    }

    // opciones de los filtros: usuarios con registros y acciones registradas
    public class FiltrosBitacora
    {
        public List<OpcionFiltro> Usuarios { get; set; } = new();
        public List<string> Acciones { get; set; } = new();
    }

    public class OpcionFiltro
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
    }
}
