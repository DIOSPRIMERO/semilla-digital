using DataAccess.Dao;
using DataAccess.Mappers.Interfaces;
using DTO;

namespace DataAccess.Mappers
{
    public class CuentaAccesoMapper : ICrudStatements, IObjectMapper
    {
        public BaseClass BuildObject(Dictionary<string, object> row)
        {
            var cuenta = new CuentaAcceso();
            cuenta.Id = int.Parse(row["Id"].ToString()!);
            cuenta.IdRol = int.Parse(row["IdRol"].ToString()!);
            cuenta.NombreRol = row["NombreRol"].ToString()!;
            cuenta.Identificacion = row["Identificacion"].ToString()!;
            cuenta.Nombre = row["Nombre"].ToString()!;
            cuenta.Correo = row["Correo"].ToString()!;
            cuenta.ClaveHash = row["ClaveHash"].ToString()!;
            cuenta.Estado = row["Estado"].ToString()!;
            cuenta.FechaCreacion = Convert.ToDateTime(row["FechaCreacion"]);
            return cuenta;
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

        // devuelve Id y Estado
        public SqlOperation GetCreateStatement(BaseClass dto)
        {
            return GetCrearCuentaStatement((CuentaAcceso)dto, "SP_CREAR_CUENTA_PROPIETARIO");
        }

        // misma respuesta, viene de la propuesta 04
        public SqlOperation GetCrearIngenieroForestalStatement(CuentaAcceso cuenta)
        {
            return GetCrearCuentaStatement(cuenta, "SP_CREAR_CUENTA_INGENIERO_FORESTAL");
        }

        private static SqlOperation GetCrearCuentaStatement(CuentaAcceso cuenta, string nombreProcedimiento)
        {
            var operation = new SqlOperation();
            operation.ProcedureName = nombreProcedimiento;
            operation.AddVarcharParam("TipoDocumento", cuenta.TipoDocumento);   // propuesta 11
            operation.AddVarcharParam("Identificacion", cuenta.Identificacion);
            operation.AddVarcharParam("Nombre", cuenta.Nombre);
            operation.AddVarcharParam("Correo", cuenta.Correo);
            operation.AddVarcharParam("ClaveHash", cuenta.ClaveHash);
            return operation;
        }

        public SqlOperation GetObtenerPorCorreoStatement(string correo)
        {
            var operation = new SqlOperation();
            operation.ProcedureName = "SP_OBTENER_CUENTA_POR_CORREO";
            operation.AddVarcharParam("Correo", correo);
            return operation;
        }

        public SqlOperation GetUpdateStatement(BaseClass dto) { throw new NotImplementedException(); }
        public SqlOperation GetDeleteStatement(BaseClass dto) { throw new NotImplementedException(); }
        public SqlOperation GetRetrieveAllStatement() { throw new NotImplementedException(); }
        public SqlOperation GetRetrieveByIdStatement(int pId) { throw new NotImplementedException(); }
    }
}
