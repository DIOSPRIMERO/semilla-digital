using DataAccess.Dao;
using DataAccess.Mappers.Interfaces;
using DTO;

namespace DataAccess.Mappers
{
    // operaciones y lecturas de los SP de cola y asignaciones (Database/StoredProcedures/SP_cola_asignaciones.sql)
    // BuildObject arma una AsignacionIngeniero; las otras filas tienen su propio método
    public class AsignacionMapper : IObjectMapper
    {
        #region Operaciones

        public SqlOperation GetColaStatement(string? provincia, string? canton, string? distrito)
        {
            var operation = new SqlOperation { ProcedureName = "SP_OBTENER_COLA_EVALUACION" };
            // los filtros vacíos se omiten: el procedimiento usa NULL por defecto
            if (!string.IsNullOrWhiteSpace(provincia)) operation.AddVarcharParam("Provincia", provincia);
            if (!string.IsNullOrWhiteSpace(canton)) operation.AddVarcharParam("Canton", canton);
            if (!string.IsNullOrWhiteSpace(distrito)) operation.AddVarcharParam("Distrito", distrito);
            return operation;
        }

        public SqlOperation GetTomarStatement(int idPropiedad, int idCuentaIngeniero)
        {
            var operation = new SqlOperation { ProcedureName = "SP_TOMAR_PROPIEDAD_COLA" };
            operation.AddIntParam("IdPropiedad", idPropiedad);
            operation.AddIntParam("IdCuentaIngeniero", idCuentaIngeniero);
            return operation;
        }

        public SqlOperation GetAsignarStatement(SolicitudAsignacion solicitud)
        {
            var operation = new SqlOperation { ProcedureName = "SP_ASIGNAR_PROPIEDAD_INGENIERO" };
            operation.AddIntParam("IdPropiedad", solicitud.IdPropiedad);
            operation.AddIntParam("IdCuentaIngeniero", solicitud.IdCuentaIngeniero);
            operation.AddIntParam("IdCuentaAdministrador", solicitud.IdCuentaAdministrador);
            if (solicitud.FechaVisitaProgramada.HasValue)
                operation.AddDatetimeParam("FechaVisitaProgramada", solicitud.FechaVisitaProgramada.Value);
            return operation;
        }

        public SqlOperation GetAsignacionesIngenieroStatement(int idCuentaIngeniero, bool soloActivas)
        {
            var operation = new SqlOperation { ProcedureName = "SP_OBTENER_ASIGNACIONES_INGENIERO" };
            operation.AddIntParam("IdCuentaIngeniero", idCuentaIngeniero);
            operation.AddBitParam("SoloActivas", soloActivas);
            return operation;
        }

        public SqlOperation GetResponderStatement(RespuestaAsignacion respuesta)
        {
            var operation = new SqlOperation { ProcedureName = "SP_RESPONDER_ASIGNACION" };
            operation.AddIntParam("IdAsignacion", respuesta.IdAsignacion);
            operation.AddIntParam("IdCuentaIngeniero", respuesta.IdCuentaIngeniero);
            operation.AddBitParam("Acepta", respuesta.Acepta);
            if (!string.IsNullOrWhiteSpace(respuesta.Motivo))
                operation.AddVarcharParam("Motivo", respuesta.Motivo);
            return operation;
        }

        public SqlOperation GetReasignarStatement(SolicitudReasignacion solicitud)
        {
            var operation = new SqlOperation { ProcedureName = "SP_REASIGNAR_PROPIEDAD" };
            operation.AddIntParam("IdAsignacion", solicitud.IdAsignacion);
            operation.AddIntParam("IdCuentaIngenieroNuevo", solicitud.IdCuentaIngenieroNuevo);
            operation.AddIntParam("IdCuentaAdministrador", solicitud.IdCuentaAdministrador);
            operation.AddVarcharParam("Motivo", solicitud.Motivo);
            if (solicitud.FechaVisitaProgramada.HasValue)
                operation.AddDatetimeParam("FechaVisitaProgramada", solicitud.FechaVisitaProgramada.Value);
            return operation;
        }

        public SqlOperation GetAsignacionesActivasStatement()
        {
            return new SqlOperation { ProcedureName = "SP_OBTENER_ASIGNACIONES_ACTIVAS" };
        }

        public SqlOperation GetIngenierosActivosStatement()
        {
            return new SqlOperation { ProcedureName = "SP_OBTENER_INGENIEROS_ACTIVOS" };
        }

        #endregion

        #region Lecturas

        public BaseClass BuildObject(Dictionary<string, object> row)
        {
            return new AsignacionIngeniero
            {
                Id = Entero(row, "IdAsignacion"),
                TipoAsignacion = Texto(row, "TipoAsignacion"),
                Estado = Texto(row, "Estado"),
                FechaAsignacion = FechaUtc(row, "FechaAsignacion"),
                FechaRespuesta = FechaUtcOpcional(row, "FechaRespuesta"),
                FechaVisitaProgramada = FechaUtcOpcional(row, "FechaVisitaProgramada"),
                FechaVisitaReal = FechaUtcOpcional(row, "FechaVisitaReal"),
                MotivoCierre = TextoOpcional(row, "MotivoCierre"),
                IdPropiedad = Entero(row, "IdPropiedad"),
                Nombre = TextoOpcional(row, "Nombre"),
                EstadoPropiedad = Texto(row, "EstadoPropiedad"),
                IdDeclaracion = Entero(row, "IdDeclaracion"),
                NumeroEnvio = Entero(row, "NumeroEnvio"),
                FechaEnvio = FechaUtc(row, "FechaEnvio"),
                Provincia = Texto(row, "Provincia"),
                Canton = Texto(row, "Canton"),
                Distrito = Texto(row, "Distrito"),
                Hectareas = Convert.ToDecimal(row["Hectareas"]),
                NombreAdministrador = TextoOpcional(row, "NombreAdministrador")
            };
        }

        public List<BaseClass> BuildObjects(List<Dictionary<string, object>> rows)
        {
            return rows.Select(BuildObject).ToList();
        }

        public PropiedadCola BuildPropiedadCola(Dictionary<string, object> row)
        {
            return new PropiedadCola
            {
                Id = Entero(row, "IdPropiedad"),
                Nombre = TextoOpcional(row, "Nombre"),
                IdDeclaracion = Entero(row, "IdDeclaracion"),
                NumeroEnvio = Entero(row, "NumeroEnvio"),
                Provincia = Texto(row, "Provincia"),
                Canton = Texto(row, "Canton"),
                Distrito = Texto(row, "Distrito"),
                Hectareas = Convert.ToDecimal(row["Hectareas"]),
                FechaRegistro = FechaUtc(row, "FechaRegistro"),
                FechaEnvio = FechaUtc(row, "FechaEnvio"),
                Estado = Texto(row, "Estado"),
                RechazoIngeniero = TextoOpcional(row, "RechazoIngeniero"),
                RechazoFecha = FechaUtcOpcional(row, "RechazoFecha"),
                RechazoMotivo = TextoOpcional(row, "RechazoMotivo")
            };
        }

        public AsignacionActiva BuildAsignacionActiva(Dictionary<string, object> row)
        {
            return new AsignacionActiva
            {
                Id = Entero(row, "IdAsignacion"),
                TipoAsignacion = Texto(row, "TipoAsignacion"),
                Estado = Texto(row, "Estado"),
                FechaAsignacion = FechaUtc(row, "FechaAsignacion"),
                FechaRespuesta = FechaUtcOpcional(row, "FechaRespuesta"),
                FechaVisitaProgramada = FechaUtcOpcional(row, "FechaVisitaProgramada"),
                DiasTranscurridos = Entero(row, "DiasTranscurridos"),
                IdPropiedad = Entero(row, "IdPropiedad"),
                Nombre = TextoOpcional(row, "Nombre"),
                EstadoPropiedad = Texto(row, "EstadoPropiedad"),
                IdDeclaracion = Entero(row, "IdDeclaracion"),
                Provincia = Texto(row, "Provincia"),
                Canton = Texto(row, "Canton"),
                Distrito = Texto(row, "Distrito"),
                Hectareas = Convert.ToDecimal(row["Hectareas"]),
                IdCuentaIngeniero = Entero(row, "IdCuentaIngeniero"),
                NombreIngeniero = Texto(row, "NombreIngeniero"),
                NombreAdministrador = TextoOpcional(row, "NombreAdministrador")
            };
        }

        public IngenieroActivo BuildIngenieroActivo(Dictionary<string, object> row)
        {
            return new IngenieroActivo
            {
                Id = Entero(row, "IdCuenta"),
                Nombre = Texto(row, "Nombre"),
                Correo = Texto(row, "Correo"),
                AsignacionesActivas = Entero(row, "AsignacionesActivas")
            };
        }

        // cada SP devuelve columnas distintas; solo se leen las que vienen
        public ResultadoAsignacion BuildResultado(Dictionary<string, object> row)
        {
            return new ResultadoAsignacion
            {
                Id = Entero(row, "IdAsignacion"),
                IdPropiedad = row.ContainsKey("IdPropiedad") ? Entero(row, "IdPropiedad") : null,
                IdAsignacionCancelada = row.ContainsKey("IdAsignacionCancelada") ? Entero(row, "IdAsignacionCancelada") : null,
                Estado = Texto(row, "Estado"),
                EstadoPropiedad = row.ContainsKey("EstadoPropiedad") ? TextoOpcional(row, "EstadoPropiedad") : null
            };
        }

        #endregion

        #region Conversiones

        private static int Entero(Dictionary<string, object> row, string columna)
            => Convert.ToInt32(row[columna]);

        private static string Texto(Dictionary<string, object> row, string columna)
            => row[columna] == DBNull.Value ? string.Empty : row[columna].ToString()!;

        private static string? TextoOpcional(Dictionary<string, object> row, string columna)
            => row[columna] == DBNull.Value ? null : row[columna].ToString();

        // la base guarda las fechas en UTC; se marcan así para que el JSON salga con "Z"
        private static DateTime FechaUtc(Dictionary<string, object> row, string columna)
            => DateTime.SpecifyKind((DateTime)row[columna], DateTimeKind.Utc);

        private static DateTime? FechaUtcOpcional(Dictionary<string, object> row, string columna)
            => row[columna] == DBNull.Value ? null : DateTime.SpecifyKind((DateTime)row[columna], DateTimeKind.Utc);

        #endregion
    }
}
