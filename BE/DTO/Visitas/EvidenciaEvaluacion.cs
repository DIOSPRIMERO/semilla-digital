using System.Text.Json.Serialization;

namespace DTO
{
    // fotografías que sube el ingeniero a la evaluación (task 90)
    // el id del ingeniero no viaja en el cuerpo, el controlador lo toma del encabezado X-Cuenta-Id
    public class RegistroEvidencias : BaseClass
    {
        public int IdVersionTecnica { get; set; }

        [JsonIgnore]
        public int IdCuentaIngeniero { get; set; }

        public List<FotoEvaluacionEntrada> Fotos { get; set; } = new List<FotoEvaluacionEntrada>();
    }

    // los datos que devuelve el widget de Cloudinary, más la observación de la foto
    // los nombres deben quedar así porque se mandan tal cual en @FotosJson
    public class FotoEvaluacionEntrada
    {
        public string PublicIdCloudinary { get; set; } = string.Empty;
        public string UrlSegura { get; set; } = string.Empty;
        public string NombreArchivo { get; set; } = string.Empty;
        public string Formato { get; set; } = string.Empty;
        public long TamanoBytes { get; set; }
        public string? Observacion { get; set; }
    }

    // una fotografía guardada en dbo.Evidencia
    public class EvidenciaEvaluacion : BaseClass
    {
        public int IdVersionTecnica { get; set; }
        public string PublicIdCloudinary { get; set; } = string.Empty;
        public string UrlSegura { get; set; } = string.Empty;
        public string NombreArchivo { get; set; } = string.Empty;
        public string Formato { get; set; } = string.Empty;
        public long TamanoBytes { get; set; }
        public string? Observacion { get; set; }
        public DateTime FechaCarga { get; set; }
    }
}
