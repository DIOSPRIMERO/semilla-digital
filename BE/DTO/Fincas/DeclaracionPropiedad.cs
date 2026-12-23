using System.Text.Json.Serialization;

namespace DTO
{
    // datos que envía el formulario de registro de finca
    // el id del dueño no viaja en el cuerpo: el controlador lo toma del encabezado X-Cuenta-Id
    public class DeclaracionPropiedad : BaseClass
    {
        [JsonIgnore]
        public int IdCuentaDueno { get; set; }

        public int? IdPropiedad { get; set; }   // solo para reenviar una finca rechazada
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

        public List<FotoDeclaracionEntrada> Fotos { get; set; } = new List<FotoDeclaracionEntrada>();
    }

    // los 5 datos que devuelve el widget de Cloudinary y que exige SP_ENVIAR_DECLARACION_PROPIEDAD
    // los nombres deben quedar exactamente así: se serializan tal cual en @FotosJson
    public class FotoDeclaracionEntrada
    {
        public string PublicIdCloudinary { get; set; } = string.Empty;
        public string UrlSegura { get; set; } = string.Empty;
        public string NombreArchivo { get; set; } = string.Empty;
        public string Formato { get; set; } = string.Empty;
        public long TamanoBytes { get; set; }
    }

    // lo que devuelve el procedimiento; Id = IdDeclaracion
    public class ResultadoDeclaracion : BaseClass
    {
        public string? Nombre { get; set; }
        public int IdPropiedad { get; set; }
        public int NumeroEnvio { get; set; }
        public string Estado { get; set; } = string.Empty;
        public int FotosRegistradas { get; set; }
    }

    public class DeclaracionGuardada : DeclaracionPropiedad
    {
        public int NumeroEnvio { get; set; }
        public DateTime FechaEnvio { get; set; }
    }
}
