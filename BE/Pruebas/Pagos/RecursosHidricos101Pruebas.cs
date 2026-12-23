using AppLogic;

namespace Pruebas.Pagos;

// task 101: pruebas de la bonificación por recursos hídricos (historia 31)
public sealed class RecursosHidricos101Pruebas
{
    // CA1 a CA4 sobre un pago base de 500 000
    [Theory]
    [InlineData(true, 0, 10, 50000)]
    [InlineData(false, 3, 15, 75000)]
    [InlineData(true, 2, 20, 100000)]
    [InlineData(false, 0, 0, 0)]
    public void SumaRiosYNacientes(bool rios, int nacientes, int porcentaje, int monto)
    {
        var (riosQuebradas, nacientesBono) = CalculadoraPago.CalcularRecursosHidricos(500000m, rios, nacientes, PorcentajesIniciales.Crear());

        Assert.Equal(porcentaje, riosQuebradas.Porcentaje + nacientesBono.Porcentaje);
        Assert.Equal(monto, riosQuebradas.Monto + nacientesBono.Monto);
    }

    [Fact]
    public void CadaNacienteSuma5PorCiento()
    {
        var (_, nacientes) = CalculadoraPago.CalcularRecursosHidricos(500000m, false, 3, PorcentajesIniciales.Crear());

        Assert.Equal(3, nacientes.Cantidad);
        Assert.Equal(5m, nacientes.PorcentajeUnitario);
    }

    [Fact]
    public void RechazaSiNoSeIndicanLosRios()
    {
        Assert.Throws<ArgumentException>(() => CalculadoraPago.CalcularRecursosHidricos(500000m, null, 0, PorcentajesIniciales.Crear()));
    }

    [Fact]
    public void RechazaNacientesNegativas()
    {
        Assert.Throws<ArgumentException>(() => CalculadoraPago.CalcularRecursosHidricos(500000m, false, -1, PorcentajesIniciales.Crear()));
    }
}
