using DataAccess.Crud;
using DTO;

namespace AppLogic
{
    public interface ISimuladorManager
    {
        CalculoPago Simular(SolicitudSimulacion? solicitud);
    }

    // simulador del propietario: usa la configuración vigente y la misma calculadora de la aprobación
    public class SimuladorManager : ISimuladorManager
    {
        public CalculoPago Simular(SolicitudSimulacion? solicitud)
        {
            if (solicitud is null)
                throw new ArgumentException("Indique los datos de la finca.");
            if (solicitud.CantidadNacientes is > 999)
                throw new ArgumentException("La cantidad de nacientes debe estar entre 0 y 999.");

            var configuracion = ErroresConfiguracionPago.Ejecutar(() => new ConfiguracionPagoCrud().ObtenerParaSimulador());
            try
            {
                return CalculadoraPago.Calcular(solicitud.Hectareas, solicitud.Vegetacion, solicitud.TieneRiosQuebradas,
                    solicitud.CantidadNacientes, solicitud.Pendiente, configuracion);
            }
            catch (ArgumentException ex)
            {
                // sin el "(Parameter ...)" que agrega .NET
                throw new ArgumentException(ex.Message.Split(" (Parameter")[0]);
            }
            catch (OverflowException)
            {
                throw new ArgumentException("El área es demasiado grande para simular el pago.");
            }
        }
    }
}
