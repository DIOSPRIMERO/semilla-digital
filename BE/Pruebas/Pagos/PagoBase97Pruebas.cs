using AppLogic;

namespace Pruebas.Pagos;

// task 97: pruebas del cálculo del pago base (historia 29)
public sealed class PagoBase97Pruebas
{
    // CA1: 10 ha a 50 000 por hectárea dan 500 000
    [Fact]
    public void DiezHectareasPorLaTarifaDan500Mil()
    {
        var pagoBase = CalculadoraPago.CalcularPagoBase(10m, PorcentajesIniciales.Crear());

        Assert.Equal(500000m, pagoBase);
    }

    // CA2: el cálculo usa las hectáreas que corrigió el ingeniero (las que recibe como aplicables)
    [Fact]
    public void UsaLasHectareasDeLaVersionTecnica()
    {
        var calculo = CalculadoraPago.Calcular(8.5m, "Otra", false, 0, "Plana", PorcentajesIniciales.Crear());

        Assert.Equal(8.5m, calculo.HectareasAplicadas);
        Assert.Equal(425000m, calculo.PagoBase);
    }

    // CA3: con una tarifa nueva el plan usa esa tarifa
    [Fact]
    public void UsaLaTarifaNueva()
    {
        var calculo = CalculadoraPago.Calcular(10m, "Otra", false, 0, "Plana", PorcentajesIniciales.Crear(tarifa: 60000m));

        Assert.Equal(60000m, calculo.TarifaAplicada);
        Assert.Equal(600000m, calculo.PagoBase);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void RechazaHectareasEnCeroONegativas(int hectareas)
    {
        Assert.Throws<ArgumentException>(() => CalculadoraPago.CalcularPagoBase(hectareas, PorcentajesIniciales.Crear()));
    }
}
