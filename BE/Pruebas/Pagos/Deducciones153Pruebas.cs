using AppLogic;

namespace Pruebas.Pagos;

// task 153: pruebas del cálculo de las deducciones (historia 132)
public sealed class Deducciones153Pruebas
{
    // CA1 y CA2: el neto es el bruto menos las dos deducciones, y cada una se ve por separado
    [Fact]
    public void RestaPlataformaEIngenieroDelBruto()
    {
        var deducciones = CalculadoraPago.CalcularDeducciones(700000m, PorcentajesIniciales.Crear());

        Assert.Equal(70000m, deducciones.MontoPlataforma);
        Assert.Equal(35000m, deducciones.MontoIngeniero);
        Assert.Equal(595000m, deducciones.MontoNeto);
        Assert.Equal(deducciones.MontoBruto - deducciones.MontoPlataforma - deducciones.MontoIngeniero, deducciones.MontoNeto);
    }

    // CA3: con 0 % el neto es igual al bruto
    [Fact]
    public void SinDeduccionesElNetoEsElBruto()
    {
        var configuracion = PorcentajesIniciales.Crear();
        configuracion.DeduccionPlataformaPct = 0m;
        configuracion.DeduccionIngenieroPct = 0m;

        var deducciones = CalculadoraPago.CalcularDeducciones(700000m, configuracion);

        Assert.Equal(0m, deducciones.MontoTotalDeducciones);
        Assert.Equal(700000m, deducciones.MontoNeto);
    }

    // el plan completo descuenta sobre el bruto con bonificaciones
    [Fact]
    public void ElPlanCompletoDescuentaSobreElBruto()
    {
        var calculo = CalculadoraPago.Calcular(10m, "BosquePrimario", true, 1, "Plana", PorcentajesIniciales.Crear());

        Assert.Equal(700000m, calculo.Deducciones.MontoBruto);
        Assert.Equal(595000m, calculo.Deducciones.MontoNeto);
    }
}
