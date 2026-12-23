using DataAccess.Crud;
using DTO;

namespace AppLogic
{
    public interface IHistorialConfiguracionManager
    {
        List<CambioConfiguracion> Obtener(int idCuenta);
    }

    // historial de parámetros: compara cada versión con la anterior y devuelve solo lo que cambió
    public class HistorialConfiguracionManager : IHistorialConfiguracionManager
    {
        private static readonly (string Nombre, Func<ConfiguracionPago, decimal> Valor)[] Parametros =
        {
            ("Pago base por hectárea", c => c.TarifaPorHectarea),
            ("Tope de bonificaciones", c => c.TopeBonificacionPct),
            ("Bosque primario", c => c.BonificacionBosquePrimarioPct),
            ("Bosque secundario", c => c.BonificacionBosqueSecundarioPct),
            ("Plantación forestal", c => c.BonificacionPlantacionPct),
            ("Ríos o quebradas", c => c.BonificacionRiosQuebradasPct),
            ("Por cada naciente", c => c.BonificacionPorNacientePct),
            ("Pendiente inclinada", c => c.BonificacionPendienteInclinadaPct),
            ("Pendiente muy inclinada", c => c.BonificacionPendienteMuyInclinadaPct),
            ("Deducción de la plataforma", c => c.DeduccionPlataformaPct),
            ("Deducción del ingeniero", c => c.DeduccionIngenieroPct)
        };

        public List<CambioConfiguracion> Obtener(int idCuenta)
            => Comparar(ErroresConsulta.Ejecutar(() => new ConfiguracionPagoCrud().ObtenerHistorial(idCuenta)));

        // las versiones llegan de la más vieja a la más nueva; el resultado va al revés
        public static List<CambioConfiguracion> Comparar(IReadOnlyList<VersionConfiguracion> versiones)
        {
            var cambios = new List<CambioConfiguracion>();
            for (var i = versiones.Count - 1; i > 0; i--)
            {
                var antes = versiones[i - 1].Configuracion;
                var despues = versiones[i].Configuracion;
                cambios.AddRange(Parametros
                    .Where(p => p.Valor(antes) != p.Valor(despues))
                    .Select(p => new CambioConfiguracion
                    {
                        Fecha = despues.VigenciaDesde,
                        Usuario = versiones[i].NombreAdministrador,
                        Parametro = p.Nombre,
                        Antes = p.Valor(antes),
                        Despues = p.Valor(despues)
                    }));
            }
            return cambios;
        }
    }
}
