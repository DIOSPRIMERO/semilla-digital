namespace AppLogic
{
    // frena la adivinación de claves: tras varios fallos seguidos el correo queda bloqueado un rato
    public class ControlIntentos
    {
        public const int MaximoFallos = 5;
        public static readonly TimeSpan Espera = TimeSpan.FromMinutes(15);

        private readonly Dictionary<string, (int Fallos, DateTimeOffset Ultimo)> _registro = new();
        private readonly object _candado = new();
        private readonly TimeProvider _reloj;

        public ControlIntentos(TimeProvider reloj)
        {
            _reloj = reloj;
        }

        public bool EstaBloqueado(string? correo)
        {
            lock (_candado)
            {
                QuitarVencidos();
                return _registro.TryGetValue(CuentaAccesoManager.NormalizarCorreo(correo), out var dato)
                    && dato.Fallos >= MaximoFallos;
            }
        }

        public void RegistrarFallo(string? correo)
        {
            lock (_candado)
            {
                string clave = CuentaAccesoManager.NormalizarCorreo(correo);
                _registro.TryGetValue(clave, out var dato);
                _registro[clave] = (dato.Fallos + 1, _reloj.GetUtcNow());
            }
        }

        public void Reiniciar(string? correo)
        {
            lock (_candado)
                _registro.Remove(CuentaAccesoManager.NormalizarCorreo(correo));
        }

        private void QuitarVencidos()
        {
            var limite = _reloj.GetUtcNow() - Espera;
            foreach (var clave in _registro.Where(r => r.Value.Ultimo <= limite).Select(r => r.Key).ToList())
                _registro.Remove(clave);
        }
    }
}
