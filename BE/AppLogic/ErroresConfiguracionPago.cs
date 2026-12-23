using Microsoft.Data.SqlClient;

namespace AppLogic;

internal static class ErroresConfiguracionPago
{
    internal static T Ejecutar<T>(Func<T> operacion)
    {
        try { return operacion(); }
        catch (SqlException ex) when (ex.Number == 53012)
        {
            throw new UnauthorizedAccessException("Se requiere una cuenta de administrador activa.", ex);
        }
        catch (SqlException ex) when (ex.Number is 53010 or 53011)
        {
            throw new ArgumentException(TraducirError(ex.Number), ex);
        }
        catch (SqlException ex) when (ex.Number is 53000 or >= 53013 and <= 53016)
        {
            throw new ConfiguracionPagoException(ex.Number, TraducirError(ex.Number), ex);
        }
    }

    private static string TraducirError(int codigo) => codigo switch
    {
        53000 => "Debe existir exactamente una configuración vigente.",
        53010 => "Revise los valores: la tarifa debe ser positiva y los porcentajes deben estar entre 0 y 100, con hasta cuatro decimales. Las deducciones deben sumar como máximo 100 %.",
        53011 => "Indique la configuración consultada previamente.",
        53013 => "Debe existir una sola configuración sin fecha de cierre.",
        53014 => "La configuración cambió. Consulte nuevamente antes de guardar.",
        53015 => "Revise las vigencias: existen versiones incompatibles.",
        53016 => "La nueva vigencia debe ser posterior a la actual. Intente nuevamente.",
        _ => throw new ArgumentOutOfRangeException(nameof(codigo))
    };
}

public sealed class ConfiguracionPagoException(int codigo, string mensaje, Exception causa)
    : Exception(mensaje, causa)
{
    public int Codigo { get; } = codigo;
}
