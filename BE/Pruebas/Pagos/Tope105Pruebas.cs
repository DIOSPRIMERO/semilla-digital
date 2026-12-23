using AppLogic;

namespace Pruebas.Pagos;

// task 105: pruebas con casos dentro y fuera del tope (historia 33)
public sealed class Tope105Pruebas
{
    // CA1: 30 % + 10 % + 5 % = 45 %, con tope de 40 % se reconoce 40 % y el bruto es 700 000
    [Fact]
    public void FueraDelTopeSeReconoceElTope()
    {
        var calculo = CalculadoraPago.Calcular(10m, "BosquePrimario", true, 1, "Plana", PorcentajesIniciales.Crear());

        Assert.Equal(45m, calculo.Bonificaciones.PorcentajeCalculado);
        Assert.Equal(40m, calculo.Bonificaciones.PorcentajeReconocido);
        Assert.Equal(700000m, calculo.Deducciones.MontoBruto);
    }

    // CA2: una suma de 30 % queda dentro del tope y se reconoce completa
    [Fact]
    public void DentroDelTopeSeReconoceCompleto()
    {
        var calculo = CalculadoraPago.Calcular(10m, "BosquePrimario", false, 0, "Plana", PorcentajesIniciales.Crear());

        Assert.Equal(30m, calculo.Bonificaciones.PorcentajeReconocido);
        Assert.Equal(0m, calculo.Bonificaciones.MontoReduccionPorTope);
        Assert.Equal(650000m, calculo.Deducciones.MontoBruto);
    }

    // CA3: con el tope cambiado a 35 % se reconoce 35 % y el bruto es 675 000
    [Fact]
    public void UsaElTopeQueCambioElAdministrador()
    {
        var calculo = CalculadoraPago.Calcular(10m, "BosquePrimario", true, 1, "Plana", PorcentajesIniciales.Crear(tope: 35m));

        Assert.Equal(35m, calculo.Bonificaciones.PorcentajeReconocido);
        Assert.Equal(675000m, calculo.Deducciones.MontoBruto);
    }

    // CA4: el plan guarda la suma teórica y cuánto quitó el tope
    [Fact]
    public void ConservaLaSumaTeoricaYLaReduccion()
    {
        var bonos = CalculadoraPago.CalcularBonificaciones(500000m, "BosquePrimario", true, 1, "Plana", PorcentajesIniciales.Crear());

        Assert.Equal(225000m, bonos.MontoSinTope);
        Assert.Equal(200000m, bonos.MontoReconocido);
        Assert.Equal(25000m, bonos.MontoReduccionPorTope);
    }

    // justo en el límite no se recorta nada
    [Fact]
    public void ExactamenteEnElTopeNoSeRecorta()
    {
        var bonos = CalculadoraPago.CalcularBonificaciones(500000m, "BosquePrimario", true, 0, "Plana", PorcentajesIniciales.Crear());

        Assert.Equal(40m, bonos.PorcentajeReconocido);
        Assert.Equal(0m, bonos.MontoReduccionPorTope);
    }
}
