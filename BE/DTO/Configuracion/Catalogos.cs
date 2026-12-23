namespace DTO
{
    public class CatalogoItem : BaseClass
    {
        public string Catalogo { get; set; } = string.Empty;      // Superficie, Vegetacion o UsoSuelo
        public string Codigo { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public bool EsSistema { get; set; }                       // solo se activa o desactiva
        public bool Activo { get; set; }
    }

    // POST y PUT api/Catalogo
    public class SolicitudCatalogoItem
    {
        public string Catalogo { get; set; } = string.Empty;
        public string Codigo { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
    }

    public class SolicitudEstadoCatalogo
    {
        public bool Activo { get; set; }
    }

    // un parámetro que cambió entre dos versiones de la configuración
    public class CambioConfiguracion
    {
        public DateTime Fecha { get; set; }     // UTC
        public string Usuario { get; set; } = string.Empty;
        public string Parametro { get; set; } = string.Empty;
        public decimal Antes { get; set; }
        public decimal Despues { get; set; }
    }

    // configuración con el nombre de quien la guardó
    public class VersionConfiguracion
    {
        public ConfiguracionPago Configuracion { get; set; } = new();
        public string NombreAdministrador { get; set; } = string.Empty;
    }

    // fila de la matriz de permisos
    public class PermisoRol : BaseClass
    {
        public string Nombre { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public bool Propietario { get; set; }
        public bool IngenieroForestal { get; set; }
        public bool Administrador { get; set; }
    }

    // datos del simulador de pago del propietario
    public class SolicitudSimulacion
    {
        public decimal? Hectareas { get; set; }
        public string? Pendiente { get; set; }
        public string? Vegetacion { get; set; }
        public bool? TieneRiosQuebradas { get; set; }
        public int? CantidadNacientes { get; set; }
    }
}
