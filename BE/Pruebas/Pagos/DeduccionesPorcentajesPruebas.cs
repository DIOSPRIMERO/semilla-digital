using AppLogic;
using DTO;

namespace Pruebas.Pagos;

public sealed class DeduccionesPorcentajesPruebas
{
    public static TheoryData<decimal?, decimal?> Invalidos => new()
    {
        { null, 5m }, { 10m, null }, { -0.0001m, 0m }, { 0m, -0.0001m },
        { 100.0001m, 0m }, { 0m, 100.0001m }, { 50m, 50.0001m },
        { 0.00001m, 0m }, { 0m, 0.00001m }
    };

    public static TheoryData<decimal, decimal> Validos => new()
    {
        { 0m, 0m }, { 100m, 0m }, { 0m, 100m }, { 99.9999m, 0.0001m },
        { 1.20000m, 5m }, { 10m, 5m }
    };

    [Theory]
    [MemberData(nameof(Invalidos))]
    public void RechazaPorcentajesInvalidos(decimal? plataforma, decimal? ingeniero) =>
        Assert.Throws<ArgumentException>(() => Validar(plataforma, ingeniero));

    [Theory]
    [MemberData(nameof(Validos))]
    public void AceptaPorcentajesValidos(decimal plataforma, decimal ingeniero) =>
        Validar(plataforma, ingeniero);

    private static void Validar(decimal? plataforma, decimal? ingeniero) =>
        DeduccionesPagoManager.ValidarPorcentajes(new DeduccionesRequest
        {
            DeduccionPlataformaPct = plataforma,
            DeduccionIngenieroPct = ingeniero
        });
}
