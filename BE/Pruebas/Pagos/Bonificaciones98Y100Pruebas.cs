using AppLogic;
using DTO;

namespace Pruebas.Pagos;

public sealed class Bonificaciones98Y100Pruebas
{
    private static ConfiguracionPago Configuracion => new()
    {
        BonificacionBosquePrimarioPct = 30m,
        BonificacionBosqueSecundarioPct = 20m,
        BonificacionPlantacionPct = 10m,
        BonificacionRiosQuebradasPct = 10m,
        BonificacionPorNacientePct = 5m
    };

    [Theory]
    [InlineData("BosquePrimario", false, 0, 30, 0, 0)]
    [InlineData("Otra", true, 2, 0, 10, 10)]
    [InlineData("BosquePrimario", true, 2, 30, 10, 10)]
    [InlineData("Otra", false, 0, 0, 0, 0)]
    [InlineData("BosqueSecundario", false, 1, 20, 0, 5)]
    [InlineData("Plantacion", false, 21, 10, 0, 105)]
    public void DesglosaLasReglas(string vegetacion, bool rios, int nacientes, int bonoVegetacion,
        int bonoRios, int bonoNacientes)
    {
        const decimal pagoBase = 500000m;
        var configuracion = Configuracion;
        var bono = CalculadoraPago.CalcularVegetacion(pagoBase, vegetacion, configuracion);
        var agua = CalculadoraPago.CalcularRecursosHidricos(pagoBase, rios, nacientes, configuracion);

        Assert.Equal(bonoVegetacion, bono.Porcentaje);
        Assert.Equal(bonoVegetacion * 5000m, bono.Monto);
        Assert.Equal(bonoRios, agua.RiosQuebradas.Porcentaje);
        Assert.Equal(bonoRios * 5000m, agua.RiosQuebradas.Monto);
        Assert.Equal(nacientes, agua.Nacientes.Cantidad);
        Assert.Equal(bonoNacientes, agua.Nacientes.Porcentaje);
        Assert.Equal(bonoNacientes * 5000m, agua.Nacientes.Monto);
    }

    [Fact]
    public void DistingueDatosAusentesDeBonosCero()
    {
        var configuracion = Configuracion;
        Assert.Throws<ArgumentException>(() => CalculadoraPago.CalcularVegetacion(1m, null, configuracion));
        Assert.Throws<ArgumentException>(() => CalculadoraPago.CalcularVegetacion(1m, "NoCatalogada", configuracion));
        Assert.Throws<ArgumentException>(() => CalculadoraPago.CalcularRecursosHidricos(1m, null, 0, configuracion));
        Assert.Throws<ArgumentException>(() => CalculadoraPago.CalcularRecursosHidricos(1m, false, null, configuracion));
        Assert.Throws<ArgumentException>(() => CalculadoraPago.CalcularRecursosHidricos(1m, false, -1, configuracion));
    }

    [Fact]
    public void ExigeConfiguracionEnAmbasEntradas()
    {
        Assert.Throws<ArgumentNullException>(() => CalculadoraPago.CalcularVegetacion(1m, "Otra", null!));
        Assert.Throws<ArgumentNullException>(() => CalculadoraPago.CalcularRecursosHidricos(1m, false, 0, null!));
    }

    [Theory]
    [InlineData(-0.01)]
    [InlineData(0.001)]
    [InlineData(1.005)]
    public void RechazaPagoBaseNegativoOConPrecisionInvalida(decimal pagoBase)
    {
        Assert.Throws<ArgumentException>(() => CalculadoraPago.CalcularVegetacion(pagoBase, "Otra", Configuracion));
        Assert.Throws<ArgumentException>(() => CalculadoraPago.CalcularRecursosHidricos(pagoBase, false, 0, Configuracion));
    }

    [Fact]
    public void PermiteUnaBaseRedondeadaACero()
    {
        Assert.Equal(0m, CalculadoraPago.CalcularVegetacion(0m, "BosquePrimario", Configuracion).Monto);
        var agua = CalculadoraPago.CalcularRecursosHidricos(0m, true, 2, Configuracion);
        Assert.Equal(0m, agua.RiosQuebradas.Monto);
        Assert.Equal(0m, agua.Nacientes.Monto);
    }

    [Fact]
    public void RechazaUnaBaseFueraDelRangoSqlInclusoSinBono()
    {
        const decimal fueraDeRango = 100000000000000000m;
        Assert.Throws<OverflowException>(() => CalculadoraPago.CalcularVegetacion(fueraDeRango, "Otra", Configuracion));
        Assert.Throws<OverflowException>(() => CalculadoraPago.CalcularRecursosHidricos(fueraDeRango, false, 0, Configuracion));
    }

    [Fact]
    public void AdmiteElLimiteSqlYRechazaUnaLineaQueLoExcede()
    {
        const decimal maximo = 99999999999999999.99m;
        var configuracion = new ConfiguracionPago
        {
            BonificacionBosquePrimarioPct = 100m,
            BonificacionRiosQuebradasPct = 100m,
            BonificacionPorNacientePct = 100m
        };
        Assert.Equal(maximo, CalculadoraPago.CalcularVegetacion(maximo, "BosquePrimario", configuracion).Monto);
        var agua = CalculadoraPago.CalcularRecursosHidricos(maximo, true, 1, configuracion);
        Assert.Equal(maximo, agua.RiosQuebradas.Monto);
        Assert.Equal(maximo, agua.Nacientes.Monto);
        Assert.Throws<OverflowException>(() =>
            CalculadoraPago.CalcularRecursosHidricos(10000000000000000m, false, 20, configuracion));
    }

    [Fact]
    public void RedondeaLosEmpatesDeCadaBonoAlejandoseDeCero()
    {
        var configuracion = new ConfiguracionPago
        {
            BonificacionBosquePrimarioPct = 10m,
            BonificacionRiosQuebradasPct = 10m,
            BonificacionPorNacientePct = 10m
        };
        Assert.Equal(0.01m, CalculadoraPago.CalcularVegetacion(0.05m, "BosquePrimario", configuracion).Monto);
        var agua = CalculadoraPago.CalcularRecursosHidricos(0.05m, true, 1, configuracion);
        Assert.Equal(0.01m, agua.RiosQuebradas.Monto);
        Assert.Equal(0.01m, agua.Nacientes.Monto);
    }
}
