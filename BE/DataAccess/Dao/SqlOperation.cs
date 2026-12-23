using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Data;

namespace DataAccess.Dao
{
    public class SqlOperation
    {
        public string ProcedureName { get; set; } = string.Empty;
        public List<SqlParameter> parameters;

        public SqlOperation()
        {
            parameters = new List<SqlParameter>();
        }

        public void AddVarcharParam(string parameterName, string parameterValue)
        {
            parameters.Add(new SqlParameter("@" + parameterName, parameterValue));
        }

        public void AddIntParam(string parameterName, int parameterValue)
        {
            parameters.Add(new SqlParameter("@" + parameterName, parameterValue));
        }

        public void AddDatetimeParam(string parameterName, DateTime parameterValue)
        {
            parameters.Add(new SqlParameter("@" + parameterName, parameterValue));
        }

        // precisión y escala iguales a las del procedimiento, para que SQL no redondee distinto
        public void AddDecimalParam(string parameterName, decimal parameterValue, byte precision, byte scale)
        {
            parameters.Add(new SqlParameter("@" + parameterName, SqlDbType.Decimal)
            {
                Precision = precision,
                Scale = scale,
                Value = parameterValue
            });
        }

        public void AddBitParam(string parameterName, bool parameterValue)
        {
            parameters.Add(new SqlParameter("@" + parameterName, SqlDbType.Bit) { Value = parameterValue });
        }
    }
}