using AppLogic;
using DTO;

namespace Pruebas.Pagos;

public sealed class ConfiguracionPagoPruebas
{
    public static TheoryData<decimal?, bool> Tarifas => new()
    {
        { null, false }, { 0m, false }, { -1m, false }, { 0.00001m, false },
        { 1000000000000000m, false }, { 0.0001m, true }, { 1.2345m, true },
        { 999999999999999.9999m, true }
    };

    [Theory]
    [MemberData(nameof(Tarifas))]
    public void ValidaLaTarifaConPrecisionDeAlmacenamiento(decimal? tarifa, bool valida)
    {
        var solicitud = new GuardarTarifaRequest { IdConfiguracionEsperada = 1, TarifaPorHectarea = tarifa };
        if (valida) ConfiguracionPagoManager.ValidarTarifa(solicitud);
        else Assert.Throws<ArgumentException>(() => ConfiguracionPagoManager.ValidarTarifa(solicitud));
    }

    public static TheoryData<decimal?, bool> Porcentajes => new()
    {
        { null, false }, { -0.0001m, false }, { 100.0001m, false }, { 10.00001m, false },
        { 0m, true }, { 100m, true }, { 5.1234m, true }
    };

    [Theory]
    [MemberData(nameof(Porcentajes))]
    public void ValidaCadaBonificacionYTope(decimal? porcentaje, bool valido)
    {
        foreach (var campo in typeof(GuardarBonificacionesRequest).GetProperties().Where(propiedad => propiedad.PropertyType == typeof(decimal?)))
        {
            var solicitud = new GuardarBonificacionesRequest
            {
                IdConfiguracionEsperada = 1,
                BonificacionBosquePrimarioPct = 40,
                BonificacionBosqueSecundarioPct = 40,
                BonificacionPlantacionPct = 40,
                BonificacionRiosQuebradasPct = 40,
                BonificacionPorNacientePct = 40,
                BonificacionPendienteInclinadaPct = 40,
                BonificacionPendienteMuyInclinadaPct = 40,
                TopeBonificacionPct = 40,
            };
            campo.SetValue(solicitud, porcentaje);
            if (valido) ConfiguracionPagoManager.ValidarBonificaciones(solicitud);
            else
            {
                var etiqueta = campo.Name switch
                {
                    "BonificacionBosquePrimarioPct" => "La bonificación por bosque primario",
                    "BonificacionBosqueSecundarioPct" => "La bonificación por bosque secundario",
                    "BonificacionPlantacionPct" => "La bonificación por plantación",
                    "BonificacionRiosQuebradasPct" => "La bonificación por ríos o quebradas",
                    "BonificacionPorNacientePct" => "La bonificación por naciente",
                    "BonificacionPendienteInclinadaPct" => "La bonificación por pendiente inclinada",
                    "BonificacionPendienteMuyInclinadaPct" => "La bonificación por pendiente muy inclinada",
                    "TopeBonificacionPct" => "El tope de bonificación",
                    _ => throw new InvalidOperationException("Falta comprobar la etiqueta del campo.")
                };
                var mensaje = Assert.Throws<ArgumentException>(
                    () => ConfiguracionPagoManager.ValidarBonificaciones(solicitud)).Message;
                Assert.Equal($"{etiqueta} debe indicarse entre 0 y 100 % con hasta cuatro decimales.", mensaje);
                Assert.DoesNotContain(campo.Name, mensaje);
            }
        }
    }

    [Fact]
    public void ExigeLaVersionConsultada() =>
        Assert.Throws<ArgumentException>(() => ConfiguracionPagoManager.ValidarTarifa(new() { TarifaPorHectarea = 100m }));
}
