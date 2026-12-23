using System.Text.Json.Serialization;

namespace DTO
{
    // fila de la cola de evaluación (SP_OBTENER_COLA_EVALUACION); Id = IdPropiedad
    public class PropiedadCola : BaseClass
    {
        public string? Nombre { get; set; }
        public int IdDeclaracion { get; set; }
        public int NumeroEnvio { get; set; }
        public string Provincia { get; set; } = string.Empty;
        public string Canton { get; set; } = string.Empty;
        public string Distrito { get; set; } = string.Empty;
        public decimal Hectareas { get; set; }
        public DateTime FechaRegistro { get; set; }   // UTC
        public DateTime FechaEnvio { get; set; }      // UTC
        public string Estado { get; set; } = string.Empty;

        // último rechazo de la declaración vigente, si lo hubo
        public string? RechazoIngeniero { get; set; }
        public DateTime? RechazoFecha { get; set; }   // UTC
        public string? RechazoMotivo { get; set; }
    }

    // asignación activa vista por el administrador (SP_OBTENER_ASIGNACIONES_ACTIVAS); Id = IdAsignacion
    public class AsignacionActiva : BaseClass
    {
        public string TipoAsignacion { get; set; } = string.Empty;
        public string Estado { get; set; } = string.Empty;
        public DateTime FechaAsignacion { get; set; }
        public DateTime? FechaRespuesta { get; set; }
        public DateTime? FechaVisitaProgramada { get; set; }
        public int DiasTranscurridos { get; set; }
        public int IdPropiedad { get; set; }
        public string? Nombre { get; set; }
        public string EstadoPropiedad { get; set; } = string.Empty;
        public int IdDeclaracion { get; set; }
        public string Provincia { get; set; } = string.Empty;
        public string Canton { get; set; } = string.Empty;
        public string Distrito { get; set; } = string.Empty;
        public decimal Hectareas { get; set; }
        public int IdCuentaIngeniero { get; set; }
        public string NombreIngeniero { get; set; } = string.Empty;
        public string? NombreAdministrador { get; set; }
    }

    // asignación vista por el ingeniero (SP_OBTENER_ASIGNACIONES_INGENIERO); Id = IdAsignacion
    public class AsignacionIngeniero : BaseClass
    {
        public string TipoAsignacion { get; set; } = string.Empty;   // Voluntaria o Administrativa
        public string Estado { get; set; } = string.Empty;
        public DateTime FechaAsignacion { get; set; }
        public DateTime? FechaRespuesta { get; set; }
        public DateTime? FechaVisitaProgramada { get; set; }
        public DateTime? FechaVisitaReal { get; set; }
        public string? MotivoCierre { get; set; }
        public int IdPropiedad { get; set; }
        public string? Nombre { get; set; }
        public string EstadoPropiedad { get; set; } = string.Empty;
        public int IdDeclaracion { get; set; }
        public int NumeroEnvio { get; set; }
        public DateTime FechaEnvio { get; set; }   // UTC
        public string Provincia { get; set; } = string.Empty;
        public string Canton { get; set; } = string.Empty;
        public string Distrito { get; set; } = string.Empty;
        public decimal Hectareas { get; set; }
        public string? NombreAdministrador { get; set; }
    }

    // ingeniero disponible para asignar (SP_OBTENER_INGENIEROS_ACTIVOS); Id = IdCuenta
    public class IngenieroActivo : BaseClass
    {
        public string Nombre { get; set; } = string.Empty;
        public string Correo { get; set; } = string.Empty;
        public int AsignacionesActivas { get; set; }
    }

    // POST api/Asignacion: el administrador asigna una finca
    // el id del administrador no viaja en el cuerpo: lo toma el controlador del encabezado X-Cuenta-Id
    public class SolicitudAsignacion : BaseClass
    {
        [JsonIgnore]
        public int IdCuentaAdministrador { get; set; }

        public int IdPropiedad { get; set; }
        public int IdCuentaIngeniero { get; set; }

        // hora de Costa Rica si viene sin zona; el Manager la pasa a UTC
        public DateTime? FechaVisitaProgramada { get; set; }
    }

    // POST api/Asignacion/{id}/Responder: el ingeniero acepta o declina
    public class RespuestaAsignacion : BaseClass
    {
        [JsonIgnore]
        public int IdAsignacion { get; set; }      // de la ruta

        [JsonIgnore]
        public int IdCuentaIngeniero { get; set; } // del encabezado X-Cuenta-Id

        public bool Acepta { get; set; }
        public string? Motivo { get; set; }        // obligatorio al declinar
    }

    // POST api/Asignacion/{id}/Reasignar: el administrador cambia de ingeniero
    public class SolicitudReasignacion : BaseClass
    {
        [JsonIgnore]
        public int IdAsignacion { get; set; }          // de la ruta

        [JsonIgnore]
        public int IdCuentaAdministrador { get; set; } // del encabezado X-Cuenta-Id

        public int IdCuentaIngenieroNuevo { get; set; }
        public string Motivo { get; set; } = string.Empty;
        public DateTime? FechaVisitaProgramada { get; set; }
    }

    // lo que devuelven los SP de tomar, asignar, responder y reasignar; Id = IdAsignacion
    public class ResultadoAsignacion : BaseClass
    {
        public int? IdPropiedad { get; set; }
        public int? IdAsignacionCancelada { get; set; }   // solo al reasignar
        public string Estado { get; set; } = string.Empty;
        public string? EstadoPropiedad { get; set; }
    }
}
