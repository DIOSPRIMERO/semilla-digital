using DTO;

namespace AppLogic
{
    public interface IBitacoraManager
    {
        List<RegistroBitacora> ObtenerBitacora(DateOnly? desde, DateOnly? hasta, int? idCuenta, string? accion);
        FiltrosBitacora ObtenerFiltros();
    }
}
