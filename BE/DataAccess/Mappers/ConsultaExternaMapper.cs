using DataAccess.Dao;
using DataAccess.Mappers.Interfaces;
using DTO;

namespace DataAccess.Mappers
{
    public class ConsultaExternaMapper : IObjectMapper
    {
        public SqlOperation GetCoordenadasStatement(int idPropiedad)
        {
            var operation = new SqlOperation { ProcedureName = "SP_OBTENER_COORDENADAS_PROPIEDAD" };
            operation.AddIntParam("IdPropiedad", idPropiedad);
            return operation;
        }

        public BaseClass BuildObject(Dictionary<string, object> row)
        {
            var consulta = new ConsultaExterna();
            consulta.IdPropiedad = Convert.ToInt32(row["IdPropiedad"]);
            consulta.Latitud = Convert.ToDecimal(row["Latitud"]);
            consulta.Longitud = Convert.ToDecimal(row["Longitud"]);
            return consulta;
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
    }
}
