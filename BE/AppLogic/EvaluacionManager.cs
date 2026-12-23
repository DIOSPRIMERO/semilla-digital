using System.ComponentModel.DataAnnotations;
using DataAccess.Crud;
using DTO;

namespace AppLogic;

public class EvaluacionManager : IEvaluacionManager
{
    public DictamenEvaluacion RegistrarResolucion(ResolucionEvaluacion datos)
    {
        ArgumentNullException.ThrowIfNull(datos);
        if (datos.IdCuentaIngeniero <= 0)
            throw new ArgumentException("Se requiere la cuenta del ingeniero.");

        datos.Resultado = (datos.Resultado ?? "").Trim();
        datos.MotivoRechazo = string.IsNullOrWhiteSpace(datos.MotivoRechazo)
            ? null : datos.MotivoRechazo.Trim();
        Validator.ValidateObject(datos, new ValidationContext(datos), true);

        if (datos.Resultado == ResultadoEvaluacion.Rechazada && datos.MotivoRechazo is null)
            throw new ArgumentException("Ingrese el motivo para rechazar la finca.");
        if (datos.Resultado == ResultadoEvaluacion.Aprobada)
            datos.MotivoRechazo = null;

        // Una sola validacion para los valores del formulario y de la resolucion.
        var tecnicos = new VersionTecnicaRequest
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
        };
        DeclaracionVersionTecnicaManager.NormalizarYValidar(tecnicos);
        datos.PendienteValidada = tecnicos.PendienteValidada;
        datos.TipoVegetacionValidada = tecnicos.TipoVegetacionValidada;
        datos.VegetacionOtraValidada = tecnicos.VegetacionOtraValidada;
        datos.UsoSueloValidado = tecnicos.UsoSueloValidado;
        datos.Observaciones = tecnicos.Observaciones;

        return DeclaracionVersionTecnicaManager.Ejecutar(
            () => new EvaluacionCrud().Registrar(datos, CalcularAprobacion));
    }

    private static CalculoPago CalcularAprobacion(
        DictamenEvaluacion dictamen, decimal hectareas, ConfiguracionPago configuracion)
    {
        try
        {
            return CalculadoraPago.Calcular(hectareas, dictamen.TipoVegetacionValidada,
                dictamen.TieneRiosQuebradasValidado, dictamen.CantidadNacientesValidada,
                dictamen.PendienteValidada, configuracion);
        }
        catch (Exception error) when (error is ArgumentException or OverflowException)
        {
            throw new VersionTecnicaException(51832, error.Message, error);
        }
    }

    public DictamenEvaluacion? ObtenerResolucion(int idAsignacion, int idCuentaAcceso)
    {
        if (idAsignacion <= 0 || idCuentaAcceso <= 0)
            throw new ArgumentException("Indique una visita y una cuenta válidas.");

        return DeclaracionVersionTecnicaManager.Ejecutar(
            () => new EvaluacionCrud().ObtenerPorAsignacion(idAsignacion, idCuentaAcceso));
    }
}
