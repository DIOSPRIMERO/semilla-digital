using DataAccess.Dao;
using DataAccess.Mappers.Interfaces;
using DTO;
using Microsoft.Data.SqlClient;
using System.Data;

namespace DataAccess.Mappers
{
    // operaciones y lecturas del formulario de evaluación (Database/StoredProcedures/SP_evaluacion_formulario.sql)
    // la fila que devuelve el guardado se lee con DeclaracionVersionTecnicaMapper
    public class EvaluacionFormularioMapper : IObjectMapper
    {
        #region Operaciones

        public SqlOperation GetObtenerStatement(int idAsignacion, int idCuentaAcceso)
        {
            var operation = new SqlOperation { ProcedureName = "SP_OBTENER_EVALUACION_ASIGNACION" };
            operation.AddIntParam("IdAsignacion", idAsignacion);
            operation.AddIntParam("IdCuentaAcceso", idCuentaAcceso);
            return operation;
        }

        public SqlOperation GetGuardarStatement(int idCuentaIngeniero, VersionTecnicaRequest datos)
        {
            var operation = new SqlOperation { ProcedureName = "SP_GUARDAR_EVALUACION_FORMULARIO" };
            operation.AddIntParam("IdCuentaIngeniero", idCuentaIngeniero);
            operation.AddIntParam("IdAsignacion", datos.IdAsignacion);
            // misma precisión que el procedimiento
            operation.AddDecimalParam("HectareasValidadas", datos.HectareasValidadas!.Value, 38, 18);
            Texto(operation, "PendienteValidada", datos.PendienteValidada);
            operation.AddBitParam("TieneRiosQuebradasValidado", datos.TieneRiosQuebradasValidado!.Value);
            operation.AddIntParam("CantidadNacientesValidada", datos.CantidadNacientesValidada!.Value);
            Texto(operation, "TipoVegetacionValidada", datos.TipoVegetacionValidada);
            Texto(operation, "VegetacionOtraValidada", datos.VegetacionOtraValidada);
            Texto(operation, "UsoSueloValidado", datos.UsoSueloValidado);
            Texto(operation, "Observaciones", datos.Observaciones);
            return operation;
        }

        #endregion

        #region Lecturas

        public BaseClass BuildObject(Dictionary<string, object> row)
        {
            var evaluacion = new EvaluacionAsignacion
            {
                Id = Convert.ToInt32(row["IdAsignacion"]),
                EstadoAsignacion = row["EstadoAsignacion"].ToString()!,
                IdCuentaIngeniero = Convert.ToInt32(row["IdCuentaIngeniero"]),
                NombreIngeniero = row["NombreIngeniero"].ToString()!,
                IdPropiedad = Convert.ToInt32(row["IdPropiedad"]),
                Nombre = TextoOpcional(row, "Nombre"),
                EstadoPropiedad = row["EstadoPropiedad"].ToString()!,
                Provincia = row["Provincia"].ToString()!,
                Canton = row["Canton"].ToString()!,
                Distrito = row["Distrito"].ToString()!,
                Hectareas = Convert.ToDecimal(row["Hectareas"]),
                PendienteDeclarada = row["PendienteDeclarada"].ToString()!,
                TieneRiosQuebradas = Convert.ToBoolean(row["TieneRiosQuebradas"]),
                CantidadNacientes = Convert.ToInt32(row["CantidadNacientes"]),
                TipoVegetacion = row["TipoVegetacion"].ToString()!,
                VegetacionOtra = TextoOpcional(row, "VegetacionOtra"),
                UsoSuelo = row["UsoSuelo"].ToString()!
            };

            if (row["IdVersionTecnica"] is not DBNull)
            {
                evaluacion.VersionTecnica = new VersionTecnicaResultado
                {
                    Id = Convert.ToInt32(row["IdVersionTecnica"]),
                    IdAsignacion = evaluacion.Id,
                    IdPropiedad = evaluacion.IdPropiedad,
                    HectareasValidadas = row["HectareasValidadas"] is DBNull ? null : Convert.ToDecimal(row["HectareasValidadas"]),
                    PendienteValidada = row["PendienteValidada"].ToString()!,
                    TieneRiosQuebradasValidado = Convert.ToBoolean(row["TieneRiosQuebradasValidado"]),
                    CantidadNacientesValidada = Convert.ToInt32(row["CantidadNacientesValidada"]),
                    TipoVegetacionValidada = row["TipoVegetacionValidada"].ToString()!,
                    VegetacionOtraValidada = TextoOpcional(row, "VegetacionOtraValidada"),
                    UsoSueloValidado = row["UsoSueloValidado"].ToString()!,
                    TieneDiscrepancias = Convert.ToBoolean(row["TieneDiscrepancias"]),
                    Observaciones = TextoOpcional(row, "Observaciones"),
                    Resultado = TextoOpcional(row, "Resultado"),
                    MotivoRechazo = TextoOpcional(row, "MotivoRechazo"),
                    // la base guarda las fechas en UTC; se marcan así para que el JSON salga con "Z"
                    FechaEvaluacion = DateTime.SpecifyKind((DateTime)row["FechaEvaluacion"], DateTimeKind.Utc)
                };
            }

            return evaluacion;
        }

        public List<BaseClass> BuildObjects(List<Dictionary<string, object>> rows)
        {
            return rows.Select(BuildObject).ToList();
        }

        #endregion

        #region Conversiones

        private static string? TextoOpcional(Dictionary<string, object> row, string columna)
            => row[columna] is DBNull ? null : row[columna].ToString();

        // NVARCHAR(MAX), igual que los parámetros del procedimiento
        private static void Texto(SqlOperation operation, string nombre, string? valor)
        {
            operation.parameters.Add(new SqlParameter("@" + nombre, SqlDbType.NVarChar, -1)
            {
                Value = (object?)valor ?? DBNull.Value
            });
        }

        #endregion
    }
}
