using AppLogic;

namespace Pruebas.Pagos;

public sealed class CalendarioPagoMensualPruebas
{
    [Theory]
    [InlineData("2026-12-01T05:59:59Z", "2026-11-01")]
    [InlineData("2026-12-01T06:00:00Z", "2026-12-01")]
    [InlineData("2027-01-01T05:59:59Z", "2026-12-01")]
    [InlineData("2027-01-01T06:00:00Z", "2027-01-01")]
    [InlineData("2028-03-01T05:59:59Z", "2028-02-01")]
    [InlineData("2028-03-01T06:00:00Z", "2028-03-01")]
    [InlineData("2026-12-01T08:00:00+02:00", "2026-12-01")]
    public void SeleccionaElMesDeCostaRica(string instante, string periodo) =>
        Assert.Equal(DateOnly.Parse(periodo), CalendarioPagoMensual.Periodo(DateTimeOffset.Parse(instante)));

    [Theory]
    [InlineData("2026-12-01T05:59:59Z", 1)]
    [InlineData("2026-12-01T05:59:59.500Z", 0.5)]
    [InlineData("2026-12-01T06:00:00Z", 900)]
    [InlineData("2027-01-01T05:59:00Z", 60)]
    public void ProgramaElCambioDeMesOElReintento(string instante, double segundos) =>
        Assert.Equal(TimeSpan.FromSeconds(segundos), CalendarioPagoMensual.Espera(DateTimeOffset.Parse(instante)));
}
