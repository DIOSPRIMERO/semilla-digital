using System.Text.Json;
using DataAccess.Dao;
using DataAccess.Mappers.Interfaces;
using DTO;

namespace DataAccess.Mappers
{
    public class DeclaracionMapper : ICrudStatements, IObjectMapper
    {
        // SP_ENVIAR_DECLARACION_PROPIEDAD devuelve IdPropiedad, IdDeclaracion, NumeroEnvio, Estado y FotosRegistradas
        public BaseClass BuildObject(Dictionary<string, object> row)
        {
            var resultado = new ResultadoDeclaracion();
            resultado.Id = int.Parse(row["IdDeclaracion"].ToString()!);
            resultado.IdPropiedad = int.Parse(row["IdPropiedad"].ToString()!);
            resultado.NumeroEnvio = int.Parse(row["NumeroEnvio"].ToString()!);
            resultado.Estado = row["Estado"].ToString()!;
            resultado.FotosRegistradas = int.Parse(row["FotosRegistradas"].ToString()!);
            resultado.Nombre = row.TryGetValue("Nombre", out var nombre) ? nombre as string : null;
            return resultado;
        }

        public List<BaseClass> BuildObjects(List<Dictionary<string, object>> rows)
        {
            var results = new List<BaseClass>();
            foreach (var row in rows)
            {
                results.Add(BuildObject(row));
            }
            return results;
        }

        public SqlOperation GetCreateStatement(BaseClass dto)
        {
            var declaracion = (DeclaracionPropiedad)dto;

            var operation = new SqlOperation();
            operation.ProcedureName = "SP_ENVIAR_DECLARACION_PROPIEDAD";
            if (declaracion.Nombre is not null)
                operation.AddVarcharParam("Nombre", declaracion.Nombre);
            operation.AddIntParam("IdCuentaDueno", declaracion.IdCuentaDueno);
            operation.AddDecimalParam("Hectareas", declaracion.Hectareas, 12, 4);
            operation.AddDecimalParam("Latitud", declaracion.Latitud, 9, 6);
            operation.AddDecimalParam("Longitud", declaracion.Longitud, 9, 6);
            operation.AddVarcharParam("Direccion", declaracion.Direccion);
            operation.AddVarcharParam("Provincia", declaracion.Provincia);
            operation.AddVarcharParam("Canton", declaracion.Canton);
            operation.AddVarcharParam("Distrito", declaracion.Distrito);
            operation.AddVarcharParam("PendienteDeclarada", declaracion.PendienteDeclarada);
            operation.AddBitParam("TieneRiosQuebradas", declaracion.TieneRiosQuebradas);
            operation.AddIntParam("CantidadNacientes", declaracion.CantidadNacientes);
            operation.AddVarcharParam("TipoVegetacion", declaracion.TipoVegetacion);
            operation.AddVarcharParam("UsoSuelo", declaracion.UsoSuelo);

            // los opcionales se omiten si vienen vacíos: el procedimiento usa NULL por defecto
            if (!string.IsNullOrWhiteSpace(declaracion.VegetacionOtra))
                operation.AddVarcharParam("VegetacionOtra", declaracion.VegetacionOtra);
            if (!string.IsNullOrWhiteSpace(declaracion.ComentarioDueno))
                operation.AddVarcharParam("ComentarioDueno", declaracion.ComentarioDueno);
            if (declaracion.IdPropiedad.HasValue)
                operation.AddIntParam("IdPropiedad", declaracion.IdPropiedad.Value);

            // arreglo JSON con las 5 claves de cada foto; [] si no hay
            operation.AddVarcharParam("FotosJson", JsonSerializer.Serialize(declaracion.Fotos));
            return operation;
        }

        public SqlOperation GetDeclaracionesStatement(int idCuentaDueno, int idPropiedad)
        {
            var operation = new SqlOperation { ProcedureName = "dbo.SP_OBTENER_DECLARACIONES_PROPIEDAD" };
            operation.AddIntParam("IdCuentaDueno", idCuentaDueno);
            operation.AddIntParam("IdPropiedad", idPropiedad);
            return operation;
        }

        public DeclaracionGuardada BuildDeclaracionGuardada(Dictionary<string, object> row)
        {
            return new DeclaracionGuardada
            {
                Id = (int)row["Id"],
                IdPropiedad = (int)row["IdPropiedad"],
                Nombre = row.TryGetValue("Nombre", out var nombre) ? nombre as string : null,
                NumeroEnvio = (int)row["NumeroEnvio"],
                Hectareas = (decimal)row["Hectareas"],
                Latitud = (decimal)row["Latitud"],
                Longitud = (decimal)row["Longitud"],
                Direccion = (string)row["Direccion"],
                Provincia = (string)row["Provincia"],
                Canton = (string)row["Canton"],
                Distrito = (string)row["Distrito"],
                PendienteDeclarada = (string)row["PendienteDeclarada"],
                TieneRiosQuebradas = (bool)row["TieneRiosQuebradas"],
                CantidadNacientes = (int)row["CantidadNacientes"],
                TipoVegetacion = (string)row["TipoVegetacion"],
                VegetacionOtra = row["VegetacionOtra"] as string,
                UsoSuelo = (string)row["UsoSuelo"],
                ComentarioDueno = row["ComentarioDueno"] as string,
                FechaEnvio = DateTime.SpecifyKind((DateTime)row["FechaEnvio"], DateTimeKind.Utc),
                Fotos = row["FotosJson"] is string fotos
                    ? JsonSerializer.Deserialize<List<FotoDeclaracionEntrada>>(fotos) ?? []
                    : []
            };
        }

        // SP_LISTAR_PROPIEDADES_DUENO: las fincas del propietario con su estado vigente
        public SqlOperation GetPropiedadesDuenoStatement(int idCuentaDueno)
        {
            var operation = new SqlOperation { ProcedureName = "dbo.SP_LISTAR_PROPIEDADES_DUENO" };
            operation.AddIntParam("IdCuentaDueno", idCuentaDueno);
            return operation;
        }

        public PropiedadDueno BuildPropiedadDueno(Dictionary<string, object> row)
        {
            return new PropiedadDueno
            {
                IdPropiedad = (int)row["IdPropiedad"],
                Nombre = row.TryGetValue("Nombre", out var nombre) ? nombre as string : null,
                Estado = (string)row["Estado"],
                FechaRegistro = DateTime.SpecifyKind((DateTime)row["FechaRegistro"], DateTimeKind.Utc),
                Hectareas = row["Hectareas"] is decimal hectareas ? hectareas : null,
                Provincia = row["Provincia"] as string,
                Canton = row["Canton"] as string,
                Distrito = row["Distrito"] as string,
                Direccion = row["Direccion"] as string
            };
        }

        // SP_OBTENER_RESULTADO_EVALUACION_DUENO: la evaluación resuelta más reciente de una finca del propietario
        public SqlOperation GetResultadoEvaluacionStatement(int idCuentaDueno, int idPropiedad)
        {
            var operation = new SqlOperation { ProcedureName = "dbo.SP_OBTENER_RESULTADO_EVALUACION_DUENO" };
            operation.AddIntParam("IdCuentaDueno", idCuentaDueno);
            operation.AddIntParam("IdPropiedad", idPropiedad);
            return operation;
        }

        public ResultadoEvaluacionDueno BuildResultadoEvaluacion(Dictionary<string, object> row)
        {
            return new ResultadoEvaluacionDueno
            {
                IdVersionTecnica = (int)row["IdVersionTecnica"],
                Resultado = (string)row["Resultado"],
                FechaEvaluacion = DateTime.SpecifyKind((DateTime)row["FechaEvaluacion"], DateTimeKind.Utc),
                Ingeniero = (string)row["Ingeniero"],
                MotivoRechazo = row["MotivoRechazo"] as string,
                Observaciones = row["Observaciones"] as string,
                TieneDiscrepancias = (bool)row["TieneDiscrepancias"],
                HectareasDeclaradas = (decimal)row["HectareasDeclaradas"],
                HectareasValidadas = row["HectareasValidadas"] is decimal validadas ? validadas : null,
                PendienteDeclarada = (string)row["PendienteDeclarada"],
                PendienteValidada = (string)row["PendienteValidada"],
                TieneRiosQuebradasDeclarado = (bool)row["TieneRiosQuebradasDeclarado"],
                TieneRiosQuebradasValidado = (bool)row["TieneRiosQuebradasValidado"],
                CantidadNacientesDeclarada = (int)row["CantidadNacientesDeclarada"],
                CantidadNacientesValidada = (int)row["CantidadNacientesValidada"],
                TipoVegetacionDeclarado = (string)row["TipoVegetacionDeclarado"],
                TipoVegetacionValidada = (string)row["TipoVegetacionValidada"],
                VegetacionOtraDeclarada = row["VegetacionOtraDeclarada"] as string,
                VegetacionOtraValidada = row["VegetacionOtraValidada"] as string,
                UsoSueloDeclarado = (string)row["UsoSueloDeclarado"],
                UsoSueloValidado = (string)row["UsoSueloValidado"],
                Evidencias = row["EvidenciasJson"] is string json
                    ? JsonSerializer.Deserialize<List<EvidenciaResultado>>(json) ?? []
                    : []
            };
        }

        public SqlOperation GetUpdateStatement(BaseClass dto) { throw new NotImplementedException(); }
        public SqlOperation GetDeleteStatement(BaseClass dto) { throw new NotImplementedException(); }
        public SqlOperation GetRetrieveAllStatement() { throw new NotImplementedException(); }
        public SqlOperation GetRetrieveByIdStatement(int pId) { throw new NotImplementedException(); }
    }
}
