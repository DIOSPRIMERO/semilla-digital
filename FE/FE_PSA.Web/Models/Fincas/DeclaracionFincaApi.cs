namespace FE_PSA.Web.Models.Fincas
{
    // POST api/Finca/EnviarDeclaracion: finca nueva, o reenvío de una rechazada si trae IdPropiedad
    // el nombre es opcional: se guarda en Propiedad.Nombre (máximo 100 caracteres)
    public class SolicitudDeclaracionFinca
    {
        public int? IdPropiedad { get; set; }
        public string? Nombre { get; set; }
        public decimal Hectareas { get; set; }
        public decimal Latitud { get; set; }
        public decimal Longitud { get; set; }
        public string Direccion { get; set; } = string.Empty;
        public string Provincia { get; set; } = string.Empty;
        public string Canton { get; set; } = string.Empty;
        public string Distrito { get; set; } = string.Empty;
        public string PendienteDeclarada { get; set; } = string.Empty;
        public bool TieneRiosQuebradas { get; set; }
        public int CantidadNacientes { get; set; }
        public string TipoVegetacion { get; set; } = string.Empty;
        public string? VegetacionOtra { get; set; }
        public string UsoSuelo { get; set; } = string.Empty;
        public string? ComentarioDueno { get; set; }
        public List<FotoDeclaracionApi> Fotos { get; set; } = new();
    }

    // las 5 claves que entrega CargaFotos y que guarda el API en FotoDeclaracion
    public class FotoDeclaracionApi
    {
        public string PublicIdCloudinary { get; set; } = string.Empty;
        public string UrlSegura { get; set; } = string.Empty;
        public string NombreArchivo { get; set; } = string.Empty;
        public string Formato { get; set; } = string.Empty;
        public long TamanoBytes { get; set; }
    }

    // respuesta del envío
    public class ResultadoDeclaracionApi
    {
        public string? Nombre { get; set; }
        public int IdPropiedad { get; set; }
        public int IdDeclaracion { get; set; }
        public int NumeroEnvio { get; set; }
        public string Estado { get; set; } = string.Empty;
        public int FotosRegistradas { get; set; }
    }
}
