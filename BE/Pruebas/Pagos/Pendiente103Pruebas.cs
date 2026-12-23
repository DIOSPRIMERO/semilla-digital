using AppLogic;

namespace Pruebas.Pagos;

// task 103: pruebas de la bonificación por pendiente (historia 32)
public sealed class Pendiente103Pruebas
{
    // CA1 a CA3 sobre un pago base de 500 000, sin otras bonificaciones
    [Theory]
    [InlineData("Plana", 0, 0)]
    [InlineData("Inclinada", 10, 50000)]
    [InlineData("MuyInclinada", 20, 100000)]
    public void AplicaElPorcentajeSegunLaPendiente(string pendiente, int porcentaje, int monto)
    {
        var bonos = CalculadoraPago.CalcularBonificaciones(500000m, "Otra", false, 0, pendiente, PorcentajesIniciales.Crear());

        Assert.Equal(porcentaje, bonos.Pendiente.Porcentaje);
        Assert.Equal(monto, bonos.Pendiente.Monto);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Muy inclinada")]
    public void RechazaUnaPendienteSinCategoria(string? pendiente)
    {
        Assert.Throws<ArgumentException>(() => CalculadoraPago.CalcularBonificaciones(500000m, "Otra", false, 0, pendiente, PorcentajesIniciales.Crear()));
    }
}
