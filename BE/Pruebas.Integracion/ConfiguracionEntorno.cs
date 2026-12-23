using System.Runtime.CompilerServices;

// SqlDao guarda una sola conexión para todo el proceso, por eso las pruebas corren una por una
[assembly: Xunit.CollectionBehavior(DisableTestParallelization = true)]

namespace Pruebas.Integracion
{
    // las pruebas mandan X-Rol-Id y X-Cuenta-Id directamente, sin iniciar sesión
    internal static class ConfiguracionEntorno
    {
        [ModuleInitializer]
        internal static void PermitirEncabezados()
            => Environment.SetEnvironmentVariable("Seguridad__PermitirEncabezados", "true");
    }
}
