namespace FE_PSA.Web.Models.Reportes
{
    // datos que devuelve el API de la bitácora; las fechas llegan en UTC

    // GET api/Bitacora
    public class RegistroBitacoraApi
    {
        public int Id { get; set; }
        public DateTime FechaHora { get; set; }
        public int IdCuentaAcceso { get; set; }
        public string NombreUsuario { get; set; } = string.Empty;
        public int IdRol { get; set; }
        public string NombreRol { get; set; } = string.Empty;
        public string Accion { get; set; } = string.Empty;
        public string TipoEntidadAfectada { get; set; } = string.Empty;
        public int? IdentificadorAfectado { get; set; }
        public int? IdPropiedad { get; set; }
        public string? NombreCuentaAfectada { get; set; }
        public string? ValorAnterior { get; set; }
        public string? ValorNuevo { get; set; }
    }

    // GET api/Bitacora/Filtros
    public class FiltrosBitacoraApi
    {
        public List<OpcionFiltroApi> Usuarios { get; set; } = new();
        public List<string> Acciones { get; set; } = new();
    }

    public class OpcionFiltroApi
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
    }
}
