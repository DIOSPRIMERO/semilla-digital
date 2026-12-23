using System.Text.Json;
using DataAccess.Dao;
using DataAccess.Mappers.Interfaces;
using DTO;

namespace DataAccess.Mappers
{
    public class EvidenciaMapper : ICrudStatements, IObjectMapper
    {
        public SqlOperation GetCreateStatement(BaseClass dto)
        {
            var datos = (RegistroEvidencias)dto;
            var operation = new SqlOperation { ProcedureName = "SP_REGISTRAR_EVIDENCIAS_EVALUACION" };
            operation.AddIntParam("IdVersionTecnica", datos.IdVersionTecnica);
            operation.AddIntParam("IdCuentaIngeniero", datos.IdCuentaIngeniero);
            // las fotos van juntas en un json, igual que en la declaración
            operation.AddVarcharParam("FotosJson", JsonSerializer.Serialize(datos.Fotos));
            return operation;
        }

        public SqlOperation GetRetrieveByIdStatement(int pId)
        {
            var operation = new SqlOperation { ProcedureName = "SP_OBTENER_EVIDENCIAS_EVALUACION" };
            operation.AddIntParam("IdVersionTecnica", pId);
            return operation;
        }

        public BaseClass BuildObject(Dictionary<string, object> row)
        {
            var evidencia = new EvidenciaEvaluacion();
            evidencia.Id = Convert.ToInt32(row["Id"]);
            evidencia.IdVersionTecnica = Convert.ToInt32(row["IdVersionTecnica"]);
            evidencia.PublicIdCloudinary = row["PublicIdCloudinary"].ToString()!;
            evidencia.UrlSegura = row["UrlSegura"].ToString()!;
            evidencia.NombreArchivo = row["NombreArchivo"].ToString()!;
            evidencia.Formato = row["Formato"].ToString()!;
            evidencia.TamanoBytes = Convert.ToInt64(row["TamanoBytes"]);
            if (row["Observacion"] != DBNull.Value)
                evidencia.Observacion = row["Observacion"].ToString();
            evidencia.FechaCarga = Convert.ToDateTime(row["FechaCarga"]);
            return evidencia;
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

        public SqlOperation GetUpdateStatement(BaseClass dto) { throw new NotImplementedException(); }
        public SqlOperation GetDeleteStatement(BaseClass dto) { throw new NotImplementedException(); }
        public SqlOperation GetRetrieveAllStatement() { throw new NotImplementedException(); }
    }
}
