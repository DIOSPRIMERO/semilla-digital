using AppLogic;
using DTO;

namespace Pruebas.Pagos;

public sealed class PendienteYTope102Y104Pruebas
{
    [Theory]
    [InlineData("Plana", 0, 30, 30, 150000, 150000)]
    [InlineData("Inclinada", 10, 40, 40, 200000, 200000)]
    [InlineData("MuyInclinada", 20, 50, 40, 250000, 200000)]
    public void AplicaElTopeALaSuma(string pendiente, int bonoPendiente, int calculado, int reconocido,
        int antes, int despues)
    {
        var configuracion = new ConfiguracionPago
        {
            BonificacionBosquePrimarioPct = 30m,
            BonificacionPendienteInclinadaPct = 10m,
            BonificacionPendienteMuyInclinadaPct = 20m,
            TopeBonificacionPct = 40m
        };
        var bonos = CalculadoraPago.CalcularBonificaciones(500000m, "BosquePrimario", false, 0, pendiente, configuracion);
        Assert.Equal(bonoPendiente, bonos.Pendiente.Porcentaje);
        Assert.Equal(calculado, bonos.PorcentajeCalculado);
        Assert.Equal(reconocido, bonos.PorcentajeReconocido);
        Assert.Equal(antes, bonos.MontoSinTope);
        Assert.Equal(despues, bonos.MontoReconocido);
        Assert.Equal(antes - despues, bonos.MontoReduccionPorTope);
    }

    [Fact]
    public void ConciliaRedondeoDelDetalleSinConfundirloConElTope()
    {
        var configuracion = new ConfiguracionPago
        {
            BonificacionBosquePrimarioPct = 5m,
            BonificacionRiosQuebradasPct = 5m,
            TopeBonificacionPct = 40m
        };
        var bonos = CalculadoraPago.CalcularBonificaciones(0.10m, "BosquePrimario", true, 0, "Plana", configuracion);
        Assert.Equal(0.01m, bonos.Vegetacion.Monto);
        Assert.Equal(0.01m, bonos.RiosQuebradas.Monto);
        Assert.Equal(-0.01m, bonos.AjusteRedondeo);
        Assert.Equal(0m, bonos.MontoReduccionPorTope);
        Assert.Equal(0.01m, bonos.MontoReconocido);
    }

    [Theory]
    [InlineData(0, 0.01, 0)]
    [InlineData(5, 0, 0.01)]
    [InlineData(40, 0, 0.01)]
    public void ExponeRedondeoYReduccionPorTopeParaConciliarElDetalle(decimal tope, decimal reduccion,
        decimal reconocido)
    {
        var configuracion = new ConfiguracionPago
        {
            BonificacionBosquePrimarioPct = 5m,
            BonificacionRiosQuebradasPct = 5m,
            TopeBonificacionPct = tope
        };
        var bonos = CalculadoraPago.CalcularBonificaciones(0.10m, "BosquePrimario", true, 0, "Plana", configuracion);
        Assert.Equal(0.02m, bonos.Vegetacion.Monto + bonos.RiosQuebradas.Monto + bonos.Nacientes.Monto + bonos.Pendiente.Monto);
        Assert.Equal(-0.01m, bonos.AjusteRedondeo);
        Assert.Equal(reduccion, bonos.MontoReduccionPorTope);
        Assert.Equal(reconocido, bonos.MontoReconocido);
        Assert.Equal(reconocido, 0.02m + bonos.AjusteRedondeo - bonos.MontoReduccionPorTope);

        var json = System.Text.Json.JsonSerializer.SerializeToElement(bonos,
            new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web));
        Assert.Equal(reduccion, json.GetProperty("montoReduccionPorTope").GetDecimal());
        Assert.Equal(-0.01m, json.GetProperty("ajusteRedondeo").GetDecimal());
        Assert.Equal(reconocido, json.GetProperty("montoReconocido").GetDecimal());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("25")]
    public void ExigeLaCategoriaTecnica(string? pendiente)
    {
        Assert.Throws<ArgumentException>(() =>
            CalculadoraPago.CalcularBonificaciones(100m, "Otra", false, 0, pendiente, new()));
    }

    [Fact]
    public void RechazaUnaLineaFueraDeRangoAunqueElBrutoConTopeQuepa()
    {
        var configuracion = new ConfiguracionPago
        {
            BonificacionPorNacientePct = 100m,
            TopeBonificacionPct = 40m
        };
        var error = Assert.Throws<OverflowException>(() =>
            CalculadoraPago.CalcularBonificaciones(10000000000000000m, "Otra", false, 20, "Plana", configuracion));

        Assert.Contains("bono por nacientes", error.Message);
    }

    [Fact]
    public void RechazaUnAjustePorTopeFueraDelLimiteNegativo()
    {
        var configuracion = new ConfiguracionPago
        {
            BonificacionBosquePrimarioPct = 100m,
            BonificacionRiosQuebradasPct = 100m,
            TopeBonificacionPct = 0m
        };
        var error = Assert.Throws<OverflowException>(() =>
            CalculadoraPago.CalcularBonificaciones(50000000000000000m, "BosquePrimario", true, 0, "Plana", configuracion));

        Assert.Contains("ajuste por tope", error.Message);
    }
}
