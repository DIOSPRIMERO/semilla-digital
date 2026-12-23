namespace AppLogic
{
    // envía los códigos OTP por correo
    public interface ICorreoConnector
    {
        Task<bool> EnviarCodigoRegistroAsync(string correo, string nombre, string codigo);
        Task<bool> EnviarCodigoRecuperacionAsync(string correo, string nombre, string codigo);
    }
}
