using DataAccess.Crud;
using DTO;
using Microsoft.Data.SqlClient;

namespace AppLogic;

public interface IPagoMensualManager
{
    GeneracionMensual Generar(int cuenta, CancellationToken cancelacion = default);
}

public sealed class PagoMensualManager(TimeProvider reloj) : IPagoMensualManager
{
    public GeneracionMensual Generar(int cuenta, CancellationToken cancelacion = default)
    {
        if (cuenta <= 0) throw new ArgumentException("Indique la cuenta administradora responsable del proceso.");
        var periodo = CalendarioPagoMensual.Periodo(reloj.GetUtcNow());
        var crud = new PagoMensualCrud();
        var pagos = new List<PagoMensualRegistrado>();
        var fallos = new List<FalloPagoMensual>();
        foreach (var plan in crud.Planes(cuenta, periodo))
        {
            cancelacion.ThrowIfCancellationRequested();
            try { pagos.Add(crud.Generar(cuenta, plan, periodo)); }
            catch (SqlException ex) when (ex.Number is >= 53810 and <= 53813)
            {
                // Cada plan tiene su transacción: un plan inválido no bloquea los demás.
                fallos.Add(new(plan, ex.Number, ex.Number switch
                {
                    53810 => "El período ya no corresponde al mes actual de Costa Rica.",
                    53811 => "El plan o la finca dejaron de ser elegibles.",
                    _ => "El cálculo aprobado del plan no está completo o no concilia."
                }));
            }
        }
        return new(periodo, pagos, fallos);
    }
}

public static class CalendarioPagoMensual
{
    // Costa Rica usa UTC-06:00, igual que el calendario de activación del plan.
    public static DateOnly Periodo(DateTimeOffset ahoraUtc)
    {
        var local = ahoraUtc.ToUniversalTime().AddHours(-6);
        return new(local.Year, local.Month, 1);
    }

    public static TimeSpan Espera(DateTimeOffset ahoraUtc)
    {
        var siguiente = Periodo(ahoraUtc).AddMonths(1).ToDateTime(TimeOnly.MinValue);
        var inicioUtc = new DateTimeOffset(siguiente, TimeSpan.FromHours(-6)).ToUniversalTime();
        // Reintentos y recuperación del mes actual, sin generar retroactivamente otros meses.
        return TimeSpan.FromTicks(Math.Min(TimeSpan.FromMinutes(15).Ticks, (inicioUtc - ahoraUtc).Ticks));
    }
}
