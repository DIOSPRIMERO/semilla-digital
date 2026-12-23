using DTO;

namespace AppLogic
{
    public interface ITokenOtpManager
    {
        Task EnviarCodigoAsync(CuentaAcceso cuenta, string proposito);
        void ValidarCodigo(CuentaAcceso cuenta, string codigoIngresado, string proposito);
        void ConfirmarCodigo(CuentaAcceso cuenta, string codigoIngresado, string proposito, string? claveHashNueva);
    }
}
