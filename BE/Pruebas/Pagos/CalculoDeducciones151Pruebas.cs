using AppLogic;
using DTO;

namespace Pruebas.Pagos;

public sealed class CalculoDeducciones151Pruebas
{
    public static TheoryData<decimal, decimal, decimal, decimal, decimal, decimal, decimal> Montos => new()
    {
        { 700000m, 10m, 5m, 70000m, 35000m, 0m, 595000m },
        { 100.01m, 50m, 50m, 50.01m, 50m, -0.01m, 0m },
        { 100.01m, 0m, 0m, 0m, 0m, 0m, 100.01m },
        { 100.01m, 0m, 100m, 0m, 100.01m, 0m, 0m },
        { 100.01m, 100m, 0m, 100.01m, 0m, 0m, 0m },
        { 0.01m, 40m, 20m, 0m, 0.01m, 0.01m, 0m },
        { 0m, 10m, 5m, 0m, 0m, 0m, 0m }
    };

    [Theory]
    [MemberData(nameof(Montos))]
    public void ConciliaRepartoAjusteYNeto(decimal bruto, decimal plataformaPct, decimal ingenieroPct,
        decimal plataforma, decimal ingeniero, decimal ajuste, decimal neto)
    {
        var resultado = CalculadoraPago.CalcularDeducciones(bruto, new()
        {
            DeduccionPlataformaPct = plataformaPct,
            DeduccionIngenieroPct = ingenieroPct
        });
        Assert.Equal(plataforma, resultado.MontoPlataforma);
        Assert.Equal(ingeniero, resultado.MontoIngeniero);
        Assert.Equal(ajuste, resultado.AjusteRedondeoIngeniero);
        Assert.Equal(neto, resultado.MontoNeto);
        Assert.Equal(bruto - neto, resultado.MontoTotalDeducciones);
        Assert.Equal(resultado.MontoTotalDeducciones, resultado.MontoPlataforma + resultado.MontoIngeniero);
    }

    [Fact]
    public void ReproduceElEjemploDelDiccionario()
    {
        var configuracion = new ConfiguracionPago
        {
            Id = 17,
            TarifaPorHectarea = 50000m,
            BonificacionBosquePrimarioPct = 30m,
            BonificacionRiosQuebradasPct = 10m,
            BonificacionPorNacientePct = 5m,
            BonificacionPendienteInclinadaPct = 10m,
            TopeBonificacionPct = 40m,
            DeduccionPlataformaPct = 10m,
            DeduccionIngenieroPct = 5m
        };
        var calculo = CalculadoraPago.Calcular(10m, "BosquePrimario", true, 2, "Inclinada", configuracion);
        Assert.Equal(17, calculo.IdConfiguracionPago);
        Assert.Equal(10m, calculo.HectareasAplicadas);
        Assert.Equal(50000m, calculo.TarifaAplicada);
        Assert.Equal(500000m, calculo.PagoBase);
        Assert.Equal(150000m, calculo.Bonificaciones.Vegetacion.Monto);
        Assert.Equal(50000m, calculo.Bonificaciones.RiosQuebradas.Monto);
        Assert.Equal(50000m, calculo.Bonificaciones.Nacientes.Monto);
        Assert.Equal(50000m, calculo.Bonificaciones.Pendiente.Monto);
        Assert.Equal(60m, calculo.Bonificaciones.PorcentajeCalculado);
        Assert.Equal(40m, calculo.Bonificaciones.PorcentajeReconocido);
        Assert.Equal(300000m, calculo.Bonificaciones.MontoSinTope);
        Assert.Equal(100000m, calculo.Bonificaciones.MontoReduccionPorTope);
        Assert.Equal(200000m, calculo.Bonificaciones.MontoReconocido);
        Assert.Equal(calculo.Bonificaciones.MontoReconocido,
            calculo.Bonificaciones.Vegetacion.Monto + calculo.Bonificaciones.RiosQuebradas.Monto
            + calculo.Bonificaciones.Nacientes.Monto + calculo.Bonificaciones.Pendiente.Monto
            + calculo.Bonificaciones.AjusteRedondeo - calculo.Bonificaciones.MontoReduccionPorTope);
        Assert.Equal(700000m, calculo.Deducciones.MontoBruto);
        Assert.Equal(70000m, calculo.Deducciones.MontoPlataforma);
        Assert.Equal(35000m, calculo.Deducciones.MontoIngeniero);
        Assert.Equal(0m, calculo.Deducciones.AjusteRedondeoIngeniero);
        Assert.Equal(595000m, calculo.Deducciones.MontoNeto);
    }

    [Theory]
    [InlineData(40, 60.0001)]
    [InlineData(101, 0)]
    [InlineData(-1, 0)]
    [InlineData(0, -1)]
    [InlineData(10.00001, 0)]
    [InlineData(0, 10.00001)]
    public void ComparteLasReglasDePorcentajesConElManager(decimal plataforma, decimal ingeniero)
    {
        var errorCalculo = Assert.Throws<ArgumentException>(() => CalculadoraPago.CalcularDeducciones(100m,
            new() { DeduccionPlataformaPct = plataforma, DeduccionIngenieroPct = ingeniero }));
        var errorManager = Assert.Throws<ArgumentException>(() => DeduccionesPagoManager.ValidarPorcentajes(
            new() { DeduccionPlataformaPct = plataforma, DeduccionIngenieroPct = ingeniero }));
        Assert.Equal(errorManager.Message, errorCalculo.Message);
    }

    [Fact]
    public void ExigeConfiguracionParaElDesgloseCompleto()
    {
        Assert.Throws<ArgumentNullException>(() =>
            CalculadoraPago.CalcularBonificaciones(100m, "Otra", false, 0, "Plana", null!));
        Assert.Throws<ArgumentNullException>(() => CalculadoraPago.CalcularDeducciones(100m, null!));
    }
}
