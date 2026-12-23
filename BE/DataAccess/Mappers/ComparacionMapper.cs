using DataAccess.Dao;
using DataAccess.Mappers.Interfaces;
using DTO;

namespace DataAccess.Mappers
{
    public class ComparacionMapper : ICrudStatements, IObjectMapper
    {
        public SqlOperation GetRetrieveByIdStatement(int pId)
        {
            var operation = new SqlOperation { ProcedureName = "SP_OBTENER_COMPARACION_EVALUACION" };
            operation.AddIntParam("IdAsignacion", pId);
            return operation;
        }

        public BaseClass BuildObject(Dictionary<string, object> row)
        {
            var v = new VersionesEvaluacion();
            v.IdAsignacion = Convert.ToInt32(row["IdAsignacion"]);
            v.IdPropiedad = Convert.ToInt32(row["IdPropiedad"]);
            v.IdDeclaracion = Convert.ToInt32(row["IdDeclaracion"]);
            v.NumeroEnvio = Convert.ToInt32(row["NumeroEnvio"]);
            v.NombreDueno = row["NombreDueno"].ToString()!;
            v.FechaEnvio = Convert.ToDateTime(row["FechaEnvio"]);
            v.NombreIngeniero = row["NombreIngeniero"].ToString()!;

            // lo que declaró el dueño
            v.Hectareas = Convert.ToDecimal(row["Hectareas"]);
            v.PendienteDeclarada = row["PendienteDeclarada"].ToString()!;
            v.TieneRiosQuebradas = Convert.ToBoolean(row["TieneRiosQuebradas"]);
            v.CantidadNacientes = Convert.ToInt32(row["CantidadNacientes"]);
            v.TipoVegetacion = row["TipoVegetacion"].ToString()!;
            v.VegetacionOtra = Texto(row, "VegetacionOtra");
            v.UsoSuelo = row["UsoSuelo"].ToString()!;

            // lo que evaluó el ingeniero, solo si ya existe la versión técnica
            if (row["IdVersionTecnica"] != DBNull.Value)
            {
                v.IdVersionTecnica = Convert.ToInt32(row["IdVersionTecnica"]);
                if (row["HectareasValidadas"] != DBNull.Value)
                    v.HectareasValidadas = Convert.ToDecimal(row["HectareasValidadas"]);
                v.PendienteValidada = Texto(row, "PendienteValidada");
                v.TieneRiosQuebradasValidado = Convert.ToBoolean(row["TieneRiosQuebradasValidado"]);
                v.CantidadNacientesValidada = Convert.ToInt32(row["CantidadNacientesValidada"]);
                v.TipoVegetacionValidada = Texto(row, "TipoVegetacionValidada");
                v.VegetacionOtraValidada = Texto(row, "VegetacionOtraValidada");
                v.UsoSueloValidado = Texto(row, "UsoSueloValidado");
                v.TieneDiscrepancias = row["TieneDiscrepancias"] != DBNull.Value && Convert.ToBoolean(row["TieneDiscrepancias"]);
                v.Resultado = Texto(row, "Resultado");
                v.FechaEvaluacion = Convert.ToDateTime(row["FechaEvaluacion"]);
            }

            return v;
        }

        public List<BaseClass> BuildObjects(List<Dictionary<string, object>> rows)
        {
            var lista = new List<BaseClass>();
            foreach (var row in rows)
            {
                lista.Add(BuildObject(row));
            }
            return lista;
        }

        private static string? Texto(Dictionary<string, object> row, string columna)
        {
            if (row[columna] == DBNull.Value)
                return null;
            return row[columna].ToString();
        }

        public SqlOperation GetCreateStatement(BaseClass dto) { throw new NotImplementedException(); }
        public SqlOperation GetUpdateStatement(BaseClass dto) { throw new NotImplementedException(); }
        public SqlOperation GetDeleteStatement(BaseClass dto) { throw new NotImplementedException(); }
        public SqlOperation GetRetrieveAllStatement() { throw new NotImplementedException(); }
    }
}
