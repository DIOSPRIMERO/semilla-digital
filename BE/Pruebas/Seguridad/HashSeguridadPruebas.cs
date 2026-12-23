using AppLogic;

namespace Pruebas.Seguridad
{
    // hash de contraseñas y códigos OTP
    public class HashSeguridadPruebas
    {
        [Fact]
        public void GenerarSha256_DevuelveElHashConocido()
        {
            // valor de referencia de SHA-256 para "abc"
            string hash = HashSeguridad.GenerarSha256("abc");

            Assert.Equal("BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD", hash);
        }

        [Fact]
        public void GenerarSha256_MismoTextoDaMismoHash()
        {
            Assert.Equal(HashSeguridad.GenerarSha256("Clave123"), HashSeguridad.GenerarSha256("Clave123"));
        }

        [Fact]
        public void Coincide_ConLaClaveCorrecta_DevuelveTrue()
        {
            string guardado = HashSeguridad.GenerarSha256("Clave123");

            Assert.True(HashSeguridad.Coincide("Clave123", guardado));
        }

        [Fact]
        public void Coincide_ConOtraClave_DevuelveFalse()
        {
            string guardado = HashSeguridad.GenerarSha256("Clave123");

            Assert.False(HashSeguridad.Coincide("Clave124", guardado));
        }

        [Fact]
        public void GenerarClave_UsaBCryptConSalDistinta()
        {
            string primera = HashSeguridad.GenerarClave("Clave123");
            string segunda = HashSeguridad.GenerarClave("Clave123");

            Assert.StartsWith("$2", primera);
            Assert.NotEqual(primera, segunda);
            Assert.True(HashSeguridad.VerificarClave("Clave123", primera));
        }

        [Fact]
        public void VerificarClave_AceptaCuentasConBCrypt()
        {
            string guardado = BCrypt.Net.BCrypt.HashPassword("Clave123");

            Assert.True(HashSeguridad.VerificarClave("Clave123", guardado));
            Assert.False(HashSeguridad.VerificarClave("Otra123", guardado));
        }

        [Fact]
        public void VerificarClave_ConHashVacio_DevuelveFalse()
        {
            Assert.False(HashSeguridad.VerificarClave("Clave123", ""));
        }
    }
}
