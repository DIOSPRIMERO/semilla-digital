using Microsoft.Data.SqlClient;

namespace API.Services
{
    // texto de un error para la respuesta: las reglas del sistema se muestran, los fallos internos no
    public static class MensajeError
    {
        private const string Generico = "No fue posible completar la operación. Intente de nuevo.";
        private const int PrimerErrorPropio = 50000;   // los THROW de los procedimientos

        public static string Para(Exception ex)
        {
            var esRegla = ex switch
            {
                SqlException sql => sql.Number >= PrimerErrorPropio,
                ArgumentException or UnauthorizedAccessException or System.ComponentModel.DataAnnotations.ValidationException => true,
                // Exception y las excepciones propias de AppLogic; las demás de .NET son fallos internos
                _ => ex.GetType() == typeof(Exception) || ex.GetType().Namespace == nameof(AppLogic)
            };
            if (esRegla) return ex.Message;

            Console.Error.WriteLine(ex);
            return Generico;
        }
    }
}
