using DTO;

namespace AppLogic
{
    public interface ICuentaAccesoManager
    {
        Task<string> RegistrarCuentaAsync(RegistroCuenta datos);
        string VerificarCuenta(VerificacionCodigo datos);
        Task<string> ReenviarCodigoRegistroAsync(SolicitudCodigo datos);
        Task<string> SolicitarRecuperacionAsync(SolicitudCodigo datos);
        string ValidarCodigoRecuperacion(VerificacionCodigo datos);
        string RestablecerClave(RestablecimientoClave datos);
    }
}
