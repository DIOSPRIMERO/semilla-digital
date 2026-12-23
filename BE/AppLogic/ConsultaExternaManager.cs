using DataAccess.Crud;
using DTO;
using Microsoft.Data.SqlClient;

namespace AppLogic
{
    // tasks 79 a 81: clima y elevación del punto registrado de la finca
    public class ConsultaExternaManager
    {
        public async Task<ConsultaExterna> ConsultarAsync(int idPropiedad)
        {
            if (idPropiedad <= 0)
                throw new Exception("Indique la finca que desea consultar.");

            ConsultaExterna consulta;
            try
            {
                consulta = new ConsultaExternaCrud().ObtenerCoordenadas(idPropiedad);
            }
            catch (SqlException ex) when (ex.Number == 52301)
            {
                throw new Exception(ex.Message);
            }

            try
            {
                await new ClimaConnector().ConsultarAsync(consulta);
            }
            catch (TaskCanceledException)
            {
                throw new Exception("El servicio de clima no respondió en 10 segundos. Puede continuar con la evaluación e intentarlo de nuevo más tarde.");
            }
            catch (HttpRequestException)
            {
                throw new Exception("No se pudo consultar el servicio de clima. Puede continuar con la evaluación e intentarlo de nuevo más tarde.");
            }

            return consulta;
        }
    }
}
