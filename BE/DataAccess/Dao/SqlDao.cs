using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;

namespace DataAccess.Dao
{
    public class SqlDao
    {
        // la cadena de conexión la pasa el API al arrancar (Program.cs), así cada uno usa la suya
        private static string connectionString = string.Empty;

        private static SqlDao? instance;

        public static void Configurar(string cadenaConexion)
        {
            connectionString = cadenaConexion;
        }

        public static SqlDao GetInstance()
        {
            if (instance == null)
            {
                instance = new SqlDao();
            }
            return instance;
        }

        internal T EnTransaccion<T>(Func<Func<SqlOperation, List<Dictionary<string, object>>>, T> operacion)
        {
            using var conexion = new SqlConnection(connectionString);
            conexion.Open();
            using var transaccion = conexion.BeginTransaction();
            var resultado = operacion(comando => Consultar(comando, conexion, transaccion));
            transaccion.Commit();
            return resultado;
        }

        public void ExecuteStoredProcedure(SqlOperation pOperation)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    using (SqlCommand cmd = conn.CreateCommand())
                    {
                        cmd.Connection = conn;
                        cmd.CommandType = System.Data.CommandType.StoredProcedure;
                        cmd.CommandText = pOperation.ProcedureName;

                        foreach (SqlParameter param in pOperation.parameters)
                        {
                            cmd.Parameters.Add(param);
                        }

                        conn.Open();
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception)
            {
                throw;
            }
        }

        public List<Dictionary<string, object>> ExecuteStoredProcedureWithQuery(SqlOperation pOperation)
        {
            using var conexion = new SqlConnection(connectionString);
            conexion.Open();
            return Consultar(pOperation, conexion, null);
        }

        private static List<Dictionary<string, object>> Consultar(
            SqlOperation operacion, SqlConnection conexion, SqlTransaction? transaccion)
        {
            using var comando = conexion.CreateCommand();
            comando.Transaction = transaccion;
            comando.CommandType = System.Data.CommandType.StoredProcedure;
            comando.CommandText = operacion.ProcedureName;
            comando.Parameters.AddRange(operacion.parameters.ToArray());
            using var lector = comando.ExecuteReader();

            var resultado = new List<Dictionary<string, object>>();
            while (lector.Read())
            {
                var fila = new Dictionary<string, object>();
                for (var indice = 0; indice < lector.FieldCount; indice++)
                    fila.Add(lector.GetName(indice), lector.GetValue(indice));
                resultado.Add(fila);
            }

            return resultado;
        }
    }
}
