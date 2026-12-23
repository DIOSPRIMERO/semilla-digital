using DataAccess.Crud;
using DTO;
using Microsoft.Data.SqlClient;

namespace AppLogic
{
    // cola de evaluación, asignación, rechazo y reasignación
    // la reasignación se permite también con la visita iniciada
    // las reglas de negocio y la concurrencia las garantizan los SP; aquí se validan los datos
    // de entrada y se traducen los errores 517xx a mensajes para el usuario
    public class AsignacionManager : IAsignacionManager
    {
        private const int LargoMotivo = 500;            // AsignacionVisita.MotivoCierre
        private const int LargoTerritorio = 100;        // DeclaracionDueno.Provincia/Canton/Distrito

        // Costa Rica no tiene horario de verano: siempre UTC-6
        private static readonly TimeSpan DesfaseCostaRica = TimeSpan.FromHours(-6);

        public List<PropiedadCola> ObtenerCola(string? provincia, string? canton, string? distrito)
        {
            return Ejecutar(() => new AsignacionCrud().ObtenerCola(
                Filtro(provincia), Filtro(canton), Filtro(distrito)));
        }

        public ResultadoAsignacion TomarPropiedad(int idPropiedad, int idCuentaIngeniero)
        {
            if (idPropiedad <= 0)
                throw new ArgumentException("Indique la finca que desea tomar.");
            if (idCuentaIngeniero <= 0)
                throw new ArgumentException("Se requiere la cuenta del ingeniero.");

            try { return new AsignacionCrud().Tomar(idPropiedad,idCuentaIngeniero); }
            catch (SqlException ex) when (ex.Number >= 51701 && ex.Number <= 51715)
            { throw new ColaAsignacionException(ex.Number,TraducirError(ex),ex); }
        }

        public ResultadoAsignacion AsignarPropiedad(SolicitudAsignacion solicitud)
        {
            if (solicitud == null)
                throw new Exception("Debe enviar los datos de la asignación.");
            if (solicitud.IdCuentaAdministrador <= 0)
                throw new Exception("Se requiere la cuenta del administrador.");
            if (solicitud.IdPropiedad <= 0)
                throw new Exception("Seleccione la finca que desea asignar.");
            if (solicitud.IdCuentaIngeniero <= 0)
                throw new Exception("Seleccione el ingeniero forestal.");

            solicitud.FechaVisitaProgramada = AUtc(solicitud.FechaVisitaProgramada);
            ValidarFechaProgramada(solicitud.FechaVisitaProgramada);

            return Ejecutar(() => new AsignacionCrud().Asignar(solicitud));
        }

        public List<AsignacionIngeniero> ObtenerAsignacionesIngeniero(int idCuentaIngeniero, bool soloActivas)
        {
            if (idCuentaIngeniero <= 0)
                throw new Exception("Se requiere la cuenta del ingeniero.");

            return Ejecutar(() => new AsignacionCrud().ObtenerAsignacionesIngeniero(idCuentaIngeniero, soloActivas));
        }

        public ResultadoAsignacion ResponderAsignacion(RespuestaAsignacion respuesta)
        {
            if (respuesta == null)
                throw new Exception("Debe enviar la respuesta a la asignación.");
            if (respuesta.IdAsignacion <= 0)
                throw new Exception("Indique la asignación que desea responder.");
            if (respuesta.IdCuentaIngeniero <= 0)
                throw new Exception("Se requiere la cuenta del ingeniero.");

            respuesta.Motivo = string.IsNullOrWhiteSpace(respuesta.Motivo) ? null : respuesta.Motivo.Trim();
            if (!respuesta.Acepta)
                ValidarMotivo(respuesta.Motivo, "Indique el motivo por el que declina la asignación.");

            return Ejecutar(() => new AsignacionCrud().Responder(respuesta));
        }

        public ResultadoAsignacion ReasignarPropiedad(SolicitudReasignacion solicitud)
        {
            if (solicitud == null)
                throw new Exception("Debe enviar los datos de la reasignación.");
            if (solicitud.IdAsignacion <= 0)
                throw new Exception("Indique la asignación que desea reasignar.");
            if (solicitud.IdCuentaAdministrador <= 0)
                throw new Exception("Se requiere la cuenta del administrador.");
            if (solicitud.IdCuentaIngenieroNuevo <= 0)
                throw new Exception("Seleccione el nuevo ingeniero forestal.");

            solicitud.Motivo = (solicitud.Motivo ?? string.Empty).Trim();
            ValidarMotivo(solicitud.Motivo, "Indique el motivo de la reasignación.");

            solicitud.FechaVisitaProgramada = AUtc(solicitud.FechaVisitaProgramada);
            ValidarFechaProgramada(solicitud.FechaVisitaProgramada);

            return Ejecutar(() => new AsignacionCrud().Reasignar(solicitud));
        }

        public List<AsignacionActiva> ObtenerAsignacionesActivas()
        {
            return Ejecutar(() => new AsignacionCrud().ObtenerAsignacionesActivas());
        }

        public List<IngenieroActivo> ObtenerIngenierosActivos()
        {
            return Ejecutar(() => new AsignacionCrud().ObtenerIngenierosActivos());
        }

        #region Validaciones

        private static string? Filtro(string? valor)
        {
            if (string.IsNullOrWhiteSpace(valor))
                return null;
            valor = valor.Trim();
            if (valor.Length > LargoTerritorio)
                throw new Exception($"Los filtros de ubicación no pueden superar {LargoTerritorio} caracteres.");
            return valor;
        }

        private static void ValidarMotivo(string? motivo, string mensajeVacio)
        {
            if (string.IsNullOrWhiteSpace(motivo))
                throw new Exception(mensajeVacio);
            if (motivo.Length > LargoMotivo)
                throw new Exception($"El motivo no puede superar {LargoMotivo} caracteres.");
        }

        private static void ValidarFechaProgramada(DateTime? fechaUtc)
        {
            if (fechaUtc.HasValue && fechaUtc.Value < DateTime.UtcNow)
                throw new Exception("La fecha de visita programada no puede ser anterior a la fecha actual.");
        }

        // la base guarda UTC; una fecha sin zona se toma como hora de Costa Rica
        private static DateTime? AUtc(DateTime? fecha)
        {
            if (!fecha.HasValue)
                return null;
            var valor = fecha.Value;
            return valor.Kind switch
            {
                DateTimeKind.Utc => valor,
                DateTimeKind.Local => valor.ToUniversalTime(),
                _ => DateTime.SpecifyKind(valor - DesfaseCostaRica, DateTimeKind.Utc)
            };
        }

        #endregion

        #region Errores

        private static T Ejecutar<T>(Func<T> operacion)
        {
            try
            {
                return operacion();
            }
            catch (SqlException ex) when (ex.Number >= 51701 && ex.Number <= 51715)
            {
                throw new Exception(TraducirError(ex));
            }
        }

        // los THROW 517xx de Database/StoredProcedures/SP_cola_asignaciones.sql
        private static string TraducirError(SqlException ex)
        {
            return ex.Number switch
            {
                51701 => "La cuenta del ingeniero debe estar activa y tener el rol Ingeniero forestal.",
                51702 => "Su cuenta debe estar activa y tener el rol Administrador.",
                51703 => "La finca no existe, está desactivada o no tiene una declaración enviada.",
                51704 => "La finca ya no está disponible en la cola. Actualice la lista.",
                51705 => "Otro usuario asignó esta finca primero. Actualice la lista.",
                51706 => "La fecha de visita programada no puede ser anterior a la fecha actual.",
                51707 => "La asignación no existe.",
                51708 => "La asignación no pertenece a su cuenta.",
                51709 => "Solo puede responder una asignación pendiente de aceptación.",
                51710 => $"Indique el motivo por el que declina la asignación (máximo {LargoMotivo} caracteres).",
                51711 => "Solo se puede reasignar una asignación activa que aún no tenga una decisión registrada.",
                51712 => "Seleccione un ingeniero distinto al actual.",
                51713 => $"Indique el motivo de la reasignación (máximo {LargoMotivo} caracteres).",
                51714 => "Faltan datos obligatorios en la solicitud.",
                _ => "No se pudo completar la operación. Intente de nuevo."
            };
        }

        #endregion
    }
}
