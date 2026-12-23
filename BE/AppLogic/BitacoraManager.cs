using DataAccess.Crud;
using DTO;

namespace AppLogic
{
    // consulta de la bitácora del administrador
    // los filtros de fecha llegan como días de Costa Rica y se convierten al rango UTC de la base
    public class BitacoraManager : IBitacoraManager
    {
        public const int MaximoRegistros = 500;
        private const int LargoAccion = 200;   // RegistroAuditoria.Accion

        // Costa Rica no tiene horario de verano: siempre UTC-6
        private static readonly TimeSpan DesfaseCostaRica = TimeSpan.FromHours(-6);

        public List<RegistroBitacora> ObtenerBitacora(DateOnly? desde, DateOnly? hasta, int? idCuenta, string? accion)
        {
            if (desde.HasValue && hasta.HasValue && desde.Value > hasta.Value)
                throw new Exception("La fecha hasta debe ser igual o posterior a la fecha desde.");
            if (idCuenta.HasValue && idCuenta.Value <= 0)
                throw new Exception("Seleccione un usuario válido.");

            accion = string.IsNullOrWhiteSpace(accion) ? null : accion.Trim();
            if (accion != null && accion.Length > LargoAccion)
                throw new Exception("Seleccione una acción válida.");

            // desde: 00:00 de ese día en Costa Rica (incluido); hasta: 00:00 del día siguiente (excluido)
            DateTime? desdeUtc = desde.HasValue ? InicioDiaUtc(desde.Value) : null;
            DateTime? hastaUtc = hasta.HasValue ? InicioDiaUtc(hasta.Value.AddDays(1)) : null;

            return new BitacoraCrud().ObtenerBitacora(desdeUtc, hastaUtc, idCuenta, accion, MaximoRegistros);
        }

        public FiltrosBitacora ObtenerFiltros()
        {
            return new BitacoraCrud().ObtenerFiltros();
        }

        private static DateTime InicioDiaUtc(DateOnly dia)
            => DateTime.SpecifyKind(dia.ToDateTime(TimeOnly.MinValue) - DesfaseCostaRica, DateTimeKind.Utc);
    }
}
