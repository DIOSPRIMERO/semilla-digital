using AppLogic;
using DTO;

namespace Pruebas.Pagos
{
    public class HistorialConfiguracionPruebas
    {
        private static VersionConfiguracion Version(int id, decimal tarifa, decimal tope) => new()
        {
            NombreAdministrador = "Admin " + id,
            Configuracion = new ConfiguracionPago
            {
                Id = id, TarifaPorHectarea = tarifa, TopeBonificacionPct = tope,
                VigenciaDesde = new DateTime(2026, id, 1, 0, 0, 0, DateTimeKind.Utc)
            }
        };

        [Fact]
        public void Comparar_DevuelveSoloLoQueCambio_DelMasRecienteAlMasViejo()
        {
            var cambios = HistorialConfiguracionManager.Comparar(
                [Version(1, 48000, 35), Version(2, 50000, 35), Version(3, 50000, 40)]);

            Assert.Collection(cambios,
                c => Assert.Equal(("Tope de bonificaciones", 35m, 40m, "Admin 3"), (c.Parametro, c.Antes, c.Despues, c.Usuario)),
                c => Assert.Equal(("Pago base por hectárea", 48000m, 50000m, "Admin 2"), (c.Parametro, c.Antes, c.Despues, c.Usuario)));
        }

        [Fact]
        public void Comparar_ConUnaSolaVersion_NoTieneCambios()
            => Assert.Empty(HistorialConfiguracionManager.Comparar([Version(1, 50000, 40)]));
    }
}
