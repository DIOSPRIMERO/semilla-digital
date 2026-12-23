using AppLogic;
using DataAccess.Mappers;
using DTO;

namespace Pruebas.Fincas;

public class NombreFinca50Pruebas
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void RechazaNombreVacioAntesDeAccederALaBase(string nombre)
    {
        var error = Assert.Throws<Exception>(() => new DeclaracionManager().EnviarDeclaracion(
            new DeclaracionPropiedad { IdCuentaDueno = 7, Nombre = nombre }));
        Assert.Contains("nombre de la finca", error.Message);
    }

    [Fact]
    public void RechazaNombreDeMasDeCienCaracteres()
    {
        var error = Assert.Throws<Exception>(() => new DeclaracionManager().EnviarDeclaracion(
            new DeclaracionPropiedad { IdCuentaDueno = 7, Nombre = new string('a', 101) }));
        Assert.Contains("100 caracteres", error.Message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  Los Pinos  ")]
    public void ConservaCompatibilidadYNormalizaNombre(string? nombre)
    {
        var datos = new DeclaracionPropiedad { IdCuentaDueno = 7, Nombre = nombre };
        // Las hectáreas inválidas detienen la llamada antes de SQL, después de validar el nombre.
        var error = Assert.Throws<Exception>(() => new DeclaracionManager().EnviarDeclaracion(datos));
        Assert.Contains("hectáreas", error.Message);
        Assert.Equal(nombre?.Trim(), datos.Nombre);
    }

    [Fact]
    public void AceptaCienCaracteresYConservaUnicode()
    {
        var datos = new DeclaracionPropiedad { IdCuentaDueno = 7, Nombre = new string('ñ', 100) };
        var error = Assert.Throws<Exception>(() => new DeclaracionManager().EnviarDeclaracion(datos));
        Assert.Contains("hectáreas", error.Message);
        var operacion = new DeclaracionMapper().GetCreateStatement(datos);
        Assert.Equal(datos.Nombre, operacion.parameters.Single(p => p.ParameterName == "@Nombre").Value);
    }

    [Fact]
    public void OmiteParametroCuandoLaLlamadaAnteriorNoEnviaNombre()
    {
        var operacion = new DeclaracionMapper().GetCreateStatement(new DeclaracionPropiedad());
        Assert.DoesNotContain(operacion.parameters, p => p.ParameterName == "@Nombre");
    }
}
