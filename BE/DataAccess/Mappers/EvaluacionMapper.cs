using DataAccess.Dao;
using DataAccess.Mappers.Interfaces;
using DTO;
using System.Text.Json;

namespace DataAccess.Mappers;

public class EvaluacionMapper : IObjectMapper
{
    public SqlOperation GetCreateStatement(BaseClass dto)
    {
        var datos = (ResolucionEvaluacion)dto;
        // Compartir los parametros tecnicos con el mismo mapper que usa el formulario.
        var operacion = new DeclaracionVersionTecnicaMapper().GetGuardarStatement(
            datos.IdCuentaIngeniero, new VersionTecnicaRequest
            {
                IdAsignacion = datos.IdAsignacion,
                HectareasValidadas = datos.HectareasValidadas,
                PendienteValidada = datos.PendienteValidada,
                TieneRiosQuebradasValidado = datos.TieneRiosQuebradasValidado,
                CantidadNacientesValidada = datos.CantidadNacientesValidada,
                TipoVegetacionValidada = datos.TipoVegetacionValidada,
                VegetacionOtraValidada = datos.VegetacionOtraValidada,
                UsoSueloValidado = datos.UsoSueloValidado,
                Observaciones = datos.Observaciones
            });
        operacion.ProcedureName = "dbo.SP_REGISTRAR_RESOLUCION_EVALUACION";
        operacion.AddVarcharParam("Resultado", datos.Resultado);
        if (datos.MotivoRechazo is not null)
            operacion.AddVarcharParam("MotivoRechazo", datos.MotivoRechazo);
        return operacion;
    }

    public SqlOperation GetConsultaStatement(int asignacion, int cuenta)
    {
        var operacion = new SqlOperation { ProcedureName = "dbo.SP_OBTENER_RESOLUCION_EVALUACION" };
        operacion.AddIntParam("IdAsignacion", asignacion);
        operacion.AddIntParam("IdCuentaAcceso", cuenta);
        return operacion;
    }

    public BaseClass BuildObject(Dictionary<string, object> fila)
    {
        var version = (VersionTecnicaResultado)new DeclaracionVersionTecnicaMapper().BuildObject(fila);
        return new DictamenEvaluacion
        {
            Calculo = fila.TryGetValue("CalculoJson", out var json) && json is string calculo
                ? JsonSerializer.Deserialize<CalculoPago>(calculo)
                    ?? throw new InvalidOperationException("El cálculo guardado es inválido.")
                : null,
            Id = version.Id,
            IdAsignacion = version.IdAsignacion,
            IdDeclaracion = version.IdDeclaracion,
            IdPropiedad = version.IdPropiedad,
            IdCuentaResponsable = fila["IdCuentaResponsable"] is int responsable ? responsable : null,
            FechaBorrador = FechaUtcOpcional(fila["FechaBorrador"]),
            FechaDecision = FechaUtcOpcional(fila["FechaDecision"]),
            HectareasValidadas = version.HectareasValidadas,
            PendienteValidada = version.PendienteValidada,
            TieneRiosQuebradasValidado = version.TieneRiosQuebradasValidado,
            CantidadNacientesValidada = version.CantidadNacientesValidada,
            TipoVegetacionValidada = version.TipoVegetacionValidada,
            VegetacionOtraValidada = version.VegetacionOtraValidada,
            UsoSueloValidado = version.UsoSueloValidado,
            TieneDiscrepancias = version.TieneDiscrepancias,
            Observaciones = version.Observaciones,
            Resultado = version.Resultado ?? "",
            MotivoRechazo = version.MotivoRechazo,
            FechaEvaluacion = version.FechaEvaluacion,
            EstadoPropiedad = Convert.ToString(fila["EstadoPropiedad"])
        };
    }

    public SqlOperation GetEntradasCalculoStatement(int idVersionTecnica)
    {
        var operacion = new SqlOperation { ProcedureName = "dbo.SP_OBTENER_ENTRADAS_CALCULO_APROBACION" };
        operacion.AddIntParam("IdVersionTecnica", idVersionTecnica);
        return operacion;
    }

    public SqlOperation GetGuardarCalculoStatement(int idVersionTecnica, CalculoPago calculo)
    {
        var operacion = new SqlOperation { ProcedureName = "dbo.SP_GUARDAR_CALCULO_APROBACION" };
        operacion.AddIntParam("IdVersionTecnica", idVersionTecnica);
        operacion.AddIntParam("IdConfiguracionPago", calculo.IdConfiguracionPago);
        operacion.AddDecimalParam("HectareasAplicadas", calculo.HectareasAplicadas, 12, 4);
        operacion.AddVarcharParam("ResultadoJson", JsonSerializer.Serialize(calculo));
        return operacion;
    }

    private static DateTime? FechaUtcOpcional(object valor) =>
        valor is DateTime fecha ? DateTime.SpecifyKind(fecha, DateTimeKind.Utc) : null;

    public List<BaseClass> BuildObjects(List<Dictionary<string, object>> filas)
        => filas.Select(BuildObject).ToList();
}
