using DataAccess.Dao;
using DataAccess.Mappers.Interfaces;
using DTO;

namespace DataAccess.Mappers
{
    public class TokenOtpMapper : ICrudStatements, IObjectMapper
    {
        public BaseClass BuildObject(Dictionary<string, object> row)
        {
            var token = new TokenOtp();
            token.Id = int.Parse(row["Id"].ToString()!);
            token.IdCuentaAcceso = int.Parse(row["IdCuentaAcceso"].ToString()!);
            token.Proposito = row["Proposito"].ToString()!;
            token.FechaEmision = Convert.ToDateTime(row["FechaEmision"]);
            token.FechaExpiracion = Convert.ToDateTime(row["FechaExpiracion"]);
            // crear no devuelve el hash ni Utilizado, obtener sí
            token.CodigoHash = row.ContainsKey("CodigoHash") ? row["CodigoHash"].ToString()!.Trim() : string.Empty;
            token.EsUtilizado = row.ContainsKey("Utilizado") && Convert.ToBoolean(row["Utilizado"]);
            return token;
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

        public SqlOperation GetCrearStatement(int idCuentaAcceso, string codigoHash, string proposito, int vigenciaSegundos)
        {
            var operation = new SqlOperation();
            operation.ProcedureName = "SP_CREAR_TOKEN_OTP";
            operation.AddIntParam("IdCuentaAcceso", idCuentaAcceso);
            operation.AddVarcharParam("CodigoHash", codigoHash);
            operation.AddVarcharParam("Proposito", proposito);
            operation.AddIntParam("VigenciaSegundos", vigenciaSegundos);
            return operation;
        }

        public SqlOperation GetObtenerStatement(int idToken, int idCuentaAcceso, string proposito)
        {
            var operation = new SqlOperation();
            operation.ProcedureName = "SP_OBTENER_TOKEN_OTP";
            operation.AddIntParam("Id", idToken);
            operation.AddIntParam("IdCuentaAcceso", idCuentaAcceso);
            operation.AddVarcharParam("Proposito", proposito);
            return operation;
        }

        // claveHashNueva solo se manda en la recuperación
        public SqlOperation GetConfirmarStatement(int idToken, int idCuentaAcceso, string proposito, string codigoHashVerificado, string? claveHashNueva)
        {
            var operation = new SqlOperation();
            operation.ProcedureName = "SP_CONFIRMAR_TOKEN_OTP";
            operation.AddIntParam("Id", idToken);
            operation.AddIntParam("IdCuentaAcceso", idCuentaAcceso);
            operation.AddVarcharParam("Proposito", proposito);
            operation.AddVarcharParam("CodigoHashVerificado", codigoHashVerificado);
            if (claveHashNueva != null)
            {
                operation.AddVarcharParam("ClaveHashNueva", claveHashNueva);
            }
            return operation;
        }

        public SqlOperation GetCreateStatement(BaseClass dto) { throw new NotImplementedException(); }
        public SqlOperation GetUpdateStatement(BaseClass dto) { throw new NotImplementedException(); }
        public SqlOperation GetDeleteStatement(BaseClass dto) { throw new NotImplementedException(); }
        public SqlOperation GetRetrieveAllStatement() { throw new NotImplementedException(); }
        public SqlOperation GetRetrieveByIdStatement(int pId) { throw new NotImplementedException(); }
    }
}
