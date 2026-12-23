namespace AppLogic
{
    // solo para desarrollo: el código sale en la consola en vez del correo
    public class CorreoDesarrolloConnector : ICorreoConnector
    {
        public Task<bool> EnviarCodigoRegistroAsync(string correo, string nombre, string codigo)
        {
            Console.WriteLine($"[CORREO DE DESARROLLO] Código de registro para {correo}: {codigo}");
            return Task.FromResult(true);
        }

        public Task<bool> EnviarCodigoRecuperacionAsync(string correo, string nombre, string codigo)
        {
            Console.WriteLine($"[CORREO DE DESARROLLO] Código de recuperación para {correo}: {codigo}");
            return Task.FromResult(true);
        }
    }
}
