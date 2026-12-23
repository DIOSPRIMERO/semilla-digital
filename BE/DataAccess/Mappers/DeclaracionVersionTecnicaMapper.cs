using DataAccess.Dao;
using DataAccess.Mappers.Interfaces;
using DTO;
using Microsoft.Data.SqlClient;
using System.Data;

namespace DataAccess.Mappers;

public class DeclaracionVersionTecnicaMapper : IObjectMapper
{
    public SqlOperation GetGuardarStatement(int cuenta, VersionTecnicaRequest datos)
    {
        var operacion = new SqlOperation { ProcedureName = "dbo.SP_GUARDAR_VERSION_TECNICA" };
        operacion.AddIntParam("IdCuentaIngeniero", cuenta);
        operacion.AddIntParam("IdAsignacion", datos.IdAsignacion);
        if (datos.HectareasValidadas.HasValue)
            operacion.AddDecimalParam("HectareasValidadas", datos.HectareasValidadas.Value, 38, 18);
        Texto(operacion, "PendienteValidada", datos.PendienteValidada);
        Texto(operacion, "TipoVegetacionValidada", datos.TipoVegetacionValidada);
        Texto(operacion, "VegetacionOtraValidada", datos.VegetacionOtraValidada);
        Texto(operacion, "UsoSueloValidado", datos.UsoSueloValidado);
        Texto(operacion, "Observaciones", datos.Observaciones);

        if (datos.TieneRiosQuebradasValidado.HasValue)
            operacion.AddBitParam("TieneRiosQuebradasValidado", datos.TieneRiosQuebradasValidado.Value);
        if (datos.CantidadNacientesValidada.HasValue)
            operacion.AddIntParam("CantidadNacientesValidada", datos.CantidadNacientesValidada.Value);

        return operacion;
    }

    public SqlOperation GetHistorialStatement(int cuenta, int propiedad)
    {
        var operacion = new SqlOperation { ProcedureName = "dbo.SP_OBTENER_VERSIONES_TECNICAS" };
        operacion.AddIntParam("IdCuentaAcceso", cuenta);
        operacion.AddIntParam("IdPropiedad", propiedad);
        return operacion;
    }

    public BaseClass BuildObject(Dictionary<string, object> fila)
    {
        return new VersionTecnicaResultado
        {
            Id = Convert.ToInt32(fila["Id"]),
            IdAsignacion = Convert.ToInt32(fila["IdAsignacion"]),
            HectareasValidadas = fila["HectareasValidadas"] is null or DBNull
                ? null : Convert.ToDecimal(fila["HectareasValidadas"]),
            IdDeclaracion = Convert.ToInt32(fila["IdDeclaracion"]),
            IdPropiedad = Convert.ToInt32(fila["IdPropiedad"]),
            PendienteValidada = Convert.ToString(fila["PendienteValidada"])!,
            TieneRiosQuebradasValidado = Convert.ToBoolean(fila["TieneRiosQuebradasValidado"]),
            CantidadNacientesValidada = Convert.ToInt32(fila["CantidadNacientesValidada"]),
            TipoVegetacionValidada = Convert.ToString(fila["TipoVegetacionValidada"])!,
            VegetacionOtraValidada = TextoOpcional(fila, "VegetacionOtraValidada"),
            UsoSueloValidado = Convert.ToString(fila["UsoSueloValidado"])!,
            TieneDiscrepancias = Convert.ToBoolean(fila["TieneDiscrepancias"]),
            Observaciones = TextoOpcional(fila, "Observaciones"),
            Resultado = TextoOpcional(fila, "Resultado"),
            MotivoRechazo = TextoOpcional(fila, "MotivoRechazo"),
            FechaEvaluacion = DateTime.SpecifyKind((DateTime)fila["FechaEvaluacion"], DateTimeKind.Utc)
        };
    }

    public List<BaseClass> BuildObjects(List<Dictionary<string, object>> filas)
        => filas.Select(BuildObject).ToList();

    private static string? TextoOpcional(Dictionary<string, object> fila, string columna)
        => fila[columna] is null or DBNull ? null : Convert.ToString(fila[columna]);

    private static void Texto(SqlOperation operacion, string nombre, string? valor)
    {
        // NVARCHAR(MAX) coincide con el procedimiento y evita truncar antes de validar en SQL.
        operacion.parameters.Add(new SqlParameter("@" + nombre, SqlDbType.NVarChar, -1)
        {
            Value = (object?)valor ?? DBNull.Value
        });
    }
}
