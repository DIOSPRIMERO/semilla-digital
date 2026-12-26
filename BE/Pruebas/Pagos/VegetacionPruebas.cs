using AppLogic;

namespace Pruebas.Pagos;

// pruebas de la bonificación por vegetación
public sealed class VegetacionPruebas
{
    // casos sobre un pago base de 500 000
    [Theory]
    [InlineData("BosquePrimario", 30, 150000)]
    [InlineData("BosqueSecundario", 20, 100000)]
    [InlineData("Plantacion", 10, 50000)]
    [InlineData("Otra", 0, 0)]
    public void AplicaElPorcentajeSegunLaVegetacion(string vegetacion, int porcentaje, int monto)
    {
        var bono = CalculadoraPago.CalcularVegetacion(500000m, vegetacion, PorcentajesIniciales.Crear());

        Assert.Equal(porcentaje, bono.Porcentaje);
        Assert.Equal(monto, bono.Monto);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Pasto")]
    public void RechazaUnaVegetacionSinCategoria(string? vegetacion)
    {
        Assert.Throws<ArgumentException>(() => CalculadoraPago.CalcularVegetacion(500000m, vegetacion, PorcentajesIniciales.Crear()));
    }
}
