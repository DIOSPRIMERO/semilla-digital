using DataAccess.Crud;
using DTO;

namespace AppLogic;

public interface IDeduccionesPagoManager
{
    void Validar(int cuenta, DeduccionesRequest? solicitud);
    DeduccionesPago Obtener(int cuenta);
    DeduccionesPago Guardar(int cuenta, GuardarDeduccionesRequest? solicitud);
}

public sealed class DeduccionesPagoManager : IDeduccionesPagoManager
{
    private readonly DeduccionesPagoCrud _crud = new();

    public void Validar(int cuenta, DeduccionesRequest? solicitud)
    {
        ErroresConfiguracionPago.Ejecutar(() =>
        {
            _crud.VerificarPermiso(cuenta);
            ValidarPorcentajes(solicitud);
            return true;
        });
    }

    public DeduccionesPago Obtener(int cuenta) => ErroresConfiguracionPago.Ejecutar(() => _crud.Obtener(cuenta));

    public DeduccionesPago Guardar(int cuenta, GuardarDeduccionesRequest? solicitud)
    {
        ValidarPorcentajes(solicitud);
        if (solicitud!.IdConfiguracionEsperada <= 0)
            throw new ArgumentException("Indique la configuración consultada previamente.");
        return ErroresConfiguracionPago.Ejecutar(() => _crud.Guardar(cuenta, solicitud));
    }

    public static void ValidarPorcentajes(DeduccionesRequest? solicitud) =>
        ValidacionDeducciones.Validar(solicitud?.DeduccionPlataformaPct, solicitud?.DeduccionIngenieroPct);

}
