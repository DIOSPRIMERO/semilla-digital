using AppLogic;
using DTO;

namespace Pruebas.Pagos;

public sealed class PagoBaseLimitesPruebas
{
    public static TheoryData<decimal, decimal, decimal> Montos => new()
    {
        { 10m, 50000m, 500000m },
        { 1.2345m, 10.1234m, 12.50m },
        { 1.005m, 1m, 1.01m },
        { 0.0001m, 0.0001m, 0m }
    };

    [Theory]
    [MemberData(nameof(Montos))]
    public void CalculaElPagoBase(decimal hectareas, decimal tarifa, decimal esperado)
    {
        Assert.Equal(esperado, CalculadoraPago.CalcularPagoBase(hectareas, new() { TarifaPorHectarea = tarifa }));
    }

    public static TheoryData<decimal?> AreasInvalidas => new()
    {
        null, 0m, -1m, 0.00001m, 100000000m
    };

    [Theory]
    [MemberData(nameof(AreasInvalidas))]
    public void RechazaUnAreaAusenteOInvalida(decimal? hectareas)
    {
        var configuracion = new ConfiguracionPago { TarifaPorHectarea = 50000m };
        Assert.Throws<ArgumentException>(() => CalculadoraPago.CalcularPagoBase(hectareas, configuracion));
    }

    public static TheoryData<decimal> TarifasInvalidas => new()
    {
        0m, -1m, 1.00001m, 1000000000000000m
    };

    [Theory]
    [MemberData(nameof(TarifasInvalidas))]
    public void RechazaTarifasInvalidas(decimal tarifa)
    {
        Assert.Throws<ArgumentException>(() => CalculadoraPago.CalcularPagoBase(1m, new() { TarifaPorHectarea = tarifa }));
    }

    [Fact]
    public void RechazaUnMontoQueNoCabeEnLaColumnaDePago()
    {
        var configuracion = new ConfiguracionPago { TarifaPorHectarea = 999999999999999.9999m };
        Assert.Throws<OverflowException>(() => CalculadoraPago.CalcularPagoBase(99999999.9999m, configuracion));
    }
}
