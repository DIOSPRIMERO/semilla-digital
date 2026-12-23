using FE_PSA.Web.Models.Fincas;

namespace FE_PSA.Web.Models.Visitas
{
    // datos que devuelve el API de cola y asignaciones; las fechas llegan en UTC

    // GET api/Cola; Id = IdPropiedad
    public class PropiedadColaApi
    {
        public int Id { get; set; }
        public string? Nombre { get; set; }
        public int IdDeclaracion { get; set; }
        public int NumeroEnvio { get; set; }
        public string Provincia { get; set; } = string.Empty;
        public string Canton { get; set; } = string.Empty;
        public string Distrito { get; set; } = string.Empty;
        public decimal Hectareas { get; set; }
        public DateTime FechaRegistro { get; set; }
        public DateTime FechaEnvio { get; set; }
        public string Estado { get; set; } = string.Empty;
        public string? RechazoIngeniero { get; set; }
        public DateTime? RechazoFecha { get; set; }
        public string? RechazoMotivo { get; set; }
    }

    // GET api/Asignacion/Mias; Id = IdAsignacion
    public class AsignacionIngenieroApi
    {
        public int Id { get; set; }
        public string TipoAsignacion { get; set; } = string.Empty;
        public string Estado { get; set; } = string.Empty;
        public DateTime FechaAsignacion { get; set; }
        public DateTime? FechaVisitaProgramada { get; set; }
        public int IdPropiedad { get; set; }
        public string? Nombre { get; set; }
        public string EstadoPropiedad { get; set; } = string.Empty;
        public int NumeroEnvio { get; set; }
        public DateTime FechaEnvio { get; set; }
        public string Provincia { get; set; } = string.Empty;
        public string Canton { get; set; } = string.Empty;
        public string Distrito { get; set; } = string.Empty;
        public decimal Hectareas { get; set; }
        public string? NombreAdministrador { get; set; }
    }

    // GET api/Asignacion/Activas; Id = IdAsignacion
    public class AsignacionActivaApi
    {
        public int Id { get; set; }
        public string TipoAsignacion { get; set; } = string.Empty;
        public string Estado { get; set; } = string.Empty;
        public DateTime FechaAsignacion { get; set; }
        public int DiasTranscurridos { get; set; }
        public int IdPropiedad { get; set; }
        public string? Nombre { get; set; }
        public string Provincia { get; set; } = string.Empty;
        public string Canton { get; set; } = string.Empty;
        public string Distrito { get; set; } = string.Empty;
        public decimal Hectareas { get; set; }
        public int IdCuentaIngeniero { get; set; }
        public string NombreIngeniero { get; set; } = string.Empty;
    }

    // GET api/Asignacion/Ingenieros; Id = IdCuenta
    public class IngenieroActivoApi
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Correo { get; set; } = string.Empty;
        public int AsignacionesActivas { get; set; }
    }

    // GET api/Evaluacion/{idAsignacion}; Id = IdAsignacion
    public class EvaluacionApi
    {
        public int Id { get; set; }
        public string EstadoAsignacion { get; set; } = string.Empty;
        public string NombreIngeniero { get; set; } = string.Empty;
        public int IdPropiedad { get; set; }
        public string? Nombre { get; set; }
        public string EstadoPropiedad { get; set; } = string.Empty;
        public string Provincia { get; set; } = string.Empty;
        public string Canton { get; set; } = string.Empty;
        public string Distrito { get; set; } = string.Empty;

        // declarado por el propietario (códigos del API)
        public decimal Hectareas { get; set; }
        public string PendienteDeclarada { get; set; } = string.Empty;
        public bool TieneRiosQuebradas { get; set; }
        public int CantidadNacientes { get; set; }
        public string TipoVegetacion { get; set; } = string.Empty;
        public string? VegetacionOtra { get; set; }
        public string UsoSuelo { get; set; } = string.Empty;

        public VersionTecnicaApi? VersionTecnica { get; set; }
    }

    // versión técnica de GET y POST api/Evaluacion; Id = IdVersionTecnica
    public class VersionTecnicaApi
    {
        public int Id { get; set; }
        public decimal? HectareasValidadas { get; set; }
        public string PendienteValidada { get; set; } = string.Empty;
        public bool TieneRiosQuebradasValidado { get; set; }
        public int CantidadNacientesValidada { get; set; }
        public string TipoVegetacionValidada { get; set; } = string.Empty;
        public string? VegetacionOtraValidada { get; set; }
        public string UsoSueloValidado { get; set; } = string.Empty;
        public bool TieneDiscrepancias { get; set; }
        public string? Observaciones { get; set; }
        public string? Resultado { get; set; }
        public DateTime FechaEvaluacion { get; set; }
    }

    // lo que piden las pantallas al asignar, reasignar y responder
    public record SolicitudAsignar(int IdPropiedad, int IdCuentaIngeniero);
    public record SolicitudReasignar(int IdAsignacion, int IdCuentaIngenieroNuevo, string? Motivo);
    public record SolicitudResponder(int IdAsignacion, bool Acepta, string? Motivo);

    // formulario de evaluación: los valores llegan con los textos de la pantalla
    public record SolicitudGuardarEvaluacion(int IdAsignacion, string? Hectareas, string? Pendiente, string? Rios,
        string? Nacientes, string? Cantidad, string? Vegetacion, string? VegetacionOtra, string? Suelo, string? Observaciones,
        List<FotoDeclaracionApi>? Fotos = null);

    public record SolicitudResolver(int IdAsignacion, bool Aprobar, string? Motivo);

    // GET api/Evidencia/ObtenerEvidencias/{idVersionTecnica}
    public class EvidenciaApi
    {
        public string PublicIdCloudinary { get; set; } = string.Empty;
        public string UrlSegura { get; set; } = string.Empty;
        public string NombreArchivo { get; set; } = string.Empty;
        public string Formato { get; set; } = string.Empty;
        public long TamanoBytes { get; set; }
        public string? Observacion { get; set; }
    }
}
