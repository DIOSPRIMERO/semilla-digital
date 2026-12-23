using Microsoft.Data.SqlClient;

namespace AppLogic
{
    // errores de los SP de panel, consulta de fincas y catálogos (524xx y 525xx)
    // se lanzan como ArgumentException: el mensaje es para el usuario
    internal static class ErroresConsulta
    {
        public static T Ejecutar<T>(Func<T> operacion)
        {
            try
            {
                return operacion();
            }
            catch (SqlException ex) when (Traducir(ex.Number) is string mensaje)
            {
                throw new ArgumentException(mensaje, ex);
            }
        }

        private static string? Traducir(int codigo) => codigo switch
        {
            52401 => "El ítem ya no existe. Actualice la página.",
            52402 => "Este catálogo lo usa el cálculo del pago: sus valores solo se pueden activar o desactivar.",
            52403 => "Ya existe un ítem con ese código.",
            52404 => "Ya existe un ítem con esa descripción.",
            52405 => "El catálogo debe conservar al menos un ítem activo.",
            52406 => "Complete el código y la descripción.",
            52501 => "Su cuenta no está activa o no tiene permiso para esta consulta.",
            52511 => "La finca no existe.",
            52512 => "La finca no está disponible para su cuenta.",
            _ => null
        };
    }
}
