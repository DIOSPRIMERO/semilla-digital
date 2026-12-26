using AppLogic;

namespace Pruebas.Seguridad
{
    // bloqueo temporal por intentos fallidos de inicio de sesión
    public class ControlIntentosPruebas
    {
        private const string Correo = "persona@example.com";
        private readonly RelojManual _reloj = new();
        private readonly ControlIntentos _intentos;

        public ControlIntentosPruebas()
        {
            _intentos = new ControlIntentos(_reloj);
        }

        [Fact]
        public void BloqueaAlLlegarAlMaximo()
        {
            Fallar(ControlIntentos.MaximoFallos - 1);
            Assert.False(_intentos.EstaBloqueado(Correo));

            Fallar(1);
            Assert.True(_intentos.EstaBloqueado(" PERSONA@example.com "));
            Assert.False(_intentos.EstaBloqueado("otra@example.com"));
        }

        [Fact]
        public void SeLiberaDespuesDeLaEspera()
        {
            Fallar(ControlIntentos.MaximoFallos);
            _reloj.Ahora += ControlIntentos.Espera;
            Assert.False(_intentos.EstaBloqueado(Correo));
        }

        [Fact]
        public void UnIngresoCorrectoReiniciaLaCuenta()
        {
            Fallar(ControlIntentos.MaximoFallos - 1);
            _intentos.Reiniciar(Correo);
            Fallar(1);
            Assert.False(_intentos.EstaBloqueado(Correo));
        }

        private void Fallar(int veces)
        {
            for (int i = 0; i < veces; i++) _intentos.RegistrarFallo(Correo);
        }

        private sealed class RelojManual : TimeProvider
        {
            public DateTimeOffset Ahora { get; set; } = new(2026, 1, 1, 8, 0, 0, TimeSpan.Zero);
            public override DateTimeOffset GetUtcNow() => Ahora;
        }
    }
}
