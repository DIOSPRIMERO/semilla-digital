using DataAccess.Crud;
using DTO;
using Microsoft.Data.SqlClient;

namespace AppLogic
{
    // formulario de evaluación técnica: carga lo declarado y el borrador, y guarda los valores observados
    // reutiliza las validaciones y los mensajes de la versión técnica (DeclaracionVersionTecnicaManager)
    public class EvaluacionFormularioManager : IEvaluacionFormularioManager
    {
        public EvaluacionAsignacion Obtener(int idAsignacion, int idCuentaAcceso)
        {
            if (idAsignacion <= 0)
                throw new ArgumentException("Indique la visita.");
            if (idCuentaAcceso <= 0)
                throw new ArgumentException("Se requiere una cuenta válida.");

            return Ejecutar(() => new EvaluacionFormularioCrud().Obtener(idAsignacion, idCuentaAcceso)
                ?? throw new ArgumentException("No se encontró la evaluación de esta visita."));
        }

        public VersionTecnicaResultado Guardar(int idAsignacion, int idCuentaIngeniero, SolicitudEvaluacionFormulario solicitud)
        {
            if (solicitud == null)
                throw new ArgumentException("Debe enviar los datos de la evaluación.");
            if (idAsignacion <= 0)
                throw new ArgumentException("Indique la visita.");
            if (idCuentaIngeniero <= 0)
                throw new ArgumentException("Se requiere la cuenta del ingeniero.");

            // el formulario no admite campos vacíos (PBI 22 CA2)
            if (solicitud.HectareasValidadas is null)
                throw new ArgumentException("Ingrese las hectáreas observadas.");
            if (string.IsNullOrWhiteSpace(solicitud.PendienteValidada))
                throw new ArgumentException("Seleccione la pendiente observada.");
            if (solicitud.TieneRiosQuebradasValidado is null)
                throw new ArgumentException("Indique si hay ríos o quebradas.");
            if (solicitud.CantidadNacientesValidada is null)
                throw new ArgumentException("Ingrese la cantidad de nacientes.");
            if (string.IsNullOrWhiteSpace(solicitud.TipoVegetacionValidada))
                throw new ArgumentException("Seleccione el tipo de vegetación observado.");
            if (string.IsNullOrWhiteSpace(solicitud.UsoSueloValidado))
                throw new ArgumentException("Seleccione el uso de suelo observado.");

            var datos = new VersionTecnicaRequest
            {
                IdAsignacion = idAsignacion,
                HectareasValidadas = solicitud.HectareasValidadas,
                PendienteValidada = solicitud.PendienteValidada,
                TieneRiosQuebradasValidado = solicitud.TieneRiosQuebradasValidado,
                CantidadNacientesValidada = solicitud.CantidadNacientesValidada,
                TipoVegetacionValidada = solicitud.TipoVegetacionValidada,
                VegetacionOtraValidada = solicitud.VegetacionOtraValidada,
                UsoSueloValidado = solicitud.UsoSueloValidado,
                Observaciones = solicitud.Observaciones
            };
            // mismas reglas que POST api/Visita/evaluacion-tecnica
            DeclaracionVersionTecnicaManager.NormalizarYValidar(datos);

            return Ejecutar(() => new EvaluacionFormularioCrud().Guardar(idCuentaIngeniero, datos));
        }

        #region Errores

        // traduce los 521xx de este formulario; los 537xx y 518xx los traduce DeclaracionVersionTecnicaManager
        private static T Ejecutar<T>(Func<T> operacion)
        {
            return DeclaracionVersionTecnicaManager.Ejecutar(() =>
            {
                try
                {
                    return operacion();
                }
                catch (SqlException ex) when (ex.Number is >= 52101 and <= 52104)
                {
                    throw new VersionTecnicaException(ex.Number, TraducirError(ex.Number), ex);
                }
            });
        }

        // los THROW 521xx de Database/StoredProcedures/SP_evaluacion_formulario.sql
        private static string TraducirError(int numero)
        {
            return numero switch
            {
                52101 => "Su cuenta debe estar activa y ser de ingeniero o administrador.",
                52102 => "La visita no existe.",
                52103 => "Esta visita está asignada a otro ingeniero.",
                52104 => "Complete todos los campos de la evaluación.",
                _ => "No se pudo completar la operación. Intente de nuevo."
            };
        }

        #endregion
    }
}
