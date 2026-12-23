using DataAccess.Dao;
using DataAccess.Mappers.Interfaces;
using DTO;

namespace DataAccess.Mappers
{
    // consultas de la bitácora (Database/StoredProcedures/SP_bitacora.sql)
    public class BitacoraMapper : IObjectMapper
    {
        #region Operaciones

        public SqlOperation GetObtenerBitacoraStatement(DateTime? desdeUtc, DateTime? hastaUtc, int? idCuenta, string? accion, int maximo)
        {
            var operation = new SqlOperation { ProcedureName = "SP_OBTENER_BITACORA" };
            // los filtros vacíos se omiten: el procedimiento usa NULL por defecto
            if (desdeUtc.HasValue) operation.AddDatetimeParam("DesdeUtc", desdeUtc.Value);
            if (hastaUtc.HasValue) operation.AddDatetimeParam("HastaUtc", hastaUtc.Value);
            if (idCuenta.HasValue) operation.AddIntParam("IdCuentaAcceso", idCuenta.Value);
            if (!string.IsNullOrWhiteSpace(accion)) operation.AddVarcharParam("Accion", accion);
            operation.AddIntParam("Maximo", maximo);
            return operation;
        }

        public SqlOperation GetObtenerFiltrosStatement()
        {
            return new SqlOperation { ProcedureName = "SP_OBTENER_FILTROS_BITACORA" };
        }

        #endregion

        #region Lecturas

        public BaseClass BuildObject(Dictionary<string, object> row)
        {
            return new RegistroBitacora
            {
                Id = Convert.ToInt32(row["Id"]),
                // la base guarda las fechas en UTC; se marcan así para que el JSON salga con "Z"
                FechaHora = DateTime.SpecifyKind((DateTime)row["FechaHora"], DateTimeKind.Utc),
                IdCuentaAcceso = Convert.ToInt32(row["IdCuentaAcceso"]),
                NombreUsuario = row["NombreUsuario"].ToString()!,
                IdRol = Convert.ToInt32(row["IdRol"]),
                NombreRol = row["NombreRol"].ToString()!,
                Accion = row["Accion"].ToString()!,
                TipoEntidadAfectada = row["TipoEntidadAfectada"].ToString()!,
                IdentificadorAfectado = EnteroOpcional(row, "IdentificadorAfectado"),
                IdPropiedad = EnteroOpcional(row, "IdPropiedad"),
                NombreCuentaAfectada = TextoOpcional(row, "NombreCuentaAfectada"),
                ValorAnterior = TextoOpcional(row, "ValorAnterior"),
                ValorNuevo = TextoOpcional(row, "ValorNuevo")
            };
        }

        public List<BaseClass> BuildObjects(List<Dictionary<string, object>> rows)
        {
            return rows.Select(BuildObject).ToList();
        }

        public FiltrosBitacora BuildFiltros(List<Dictionary<string, object>> rows)
        {
            var filtros = new FiltrosBitacora();
            foreach (var row in rows)
            {
                if (row["Tipo"].ToString() == "Usuario")
                    filtros.Usuarios.Add(new OpcionFiltro { Id = int.Parse(row["Valor"].ToString()!), Nombre = row["Texto"].ToString()! });
                else
                    filtros.Acciones.Add(row["Valor"].ToString()!);
            }
            return filtros;
        }

        #endregion

        #region Conversiones

        private static int? EnteroOpcional(Dictionary<string, object> row, string columna)
            => row[columna] is DBNull ? null : Convert.ToInt32(row[columna]);

        private static string? TextoOpcional(Dictionary<string, object> row, string columna)
            => row[columna] is DBNull ? null : row[columna].ToString();

        #endregion
    }
}
