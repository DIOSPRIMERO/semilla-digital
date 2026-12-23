using AppLogic;
using DTO;

namespace Pruebas.Seguridad
{
    // reglas del registro: contraseña, correo y datos obligatorios
    public class CuentaAccesoManagerPruebas
    {
        [Theory]
        [InlineData("Clave123")]
        [InlineData("SemillaDigital2026")]
        public void CumplePoliticaClave_ConClaveValida_DevuelveTrue(string clave)
        {
            Assert.True(CuentaAccesoManager.CumplePoliticaClave(clave));
        }

        [Theory]
        [InlineData("")]
        [InlineData("Cla123")]        // menos de 8
        [InlineData("clave1234")]     // sin mayúscula
        [InlineData("CLAVE1234")]     // sin minúscula
        [InlineData("ClaveSinNum")]   // sin número
        public void CumplePoliticaClave_ConClaveInvalida_DevuelveFalse(string clave)
        {
            Assert.False(CuentaAccesoManager.CumplePoliticaClave(clave));
        }

        [Theory]
        [InlineData("usuario@correo.com", true)]
        [InlineData("usuario@correo", false)]
        [InlineData("usuario.correo.com", false)]
        [InlineData("", false)]
        public void EsCorreoValido_RevisaElFormato(string correo, bool esperado)
        {
            Assert.Equal(esperado, CuentaAccesoManager.EsCorreoValido(correo));
        }

        [Fact]
        public void NormalizarCorreo_QuitaEspaciosYPasaAMinusculas()
        {
            Assert.Equal("usuario@correo.com", CuentaAccesoManager.NormalizarCorreo("  Usuario@Correo.COM "));
        }

        [Fact]
        public void ValidarDatosRegistro_ConDatosCompletos_NoLanzaError()
        {
            var datos = CrearRegistroValido();

            var error = Record.Exception(() => CuentaAccesoManager.ValidarDatosRegistro(datos));

            Assert.Null(error);
        }

        [Fact]
        public void ValidarDatosRegistro_SinIdentificacion_LanzaError()
        {
            var datos = CrearRegistroValido();
            datos.Identificacion = "";

            var error = Assert.Throws<Exception>(() => CuentaAccesoManager.ValidarDatosRegistro(datos));

            Assert.Contains("identificación", error.Message);
        }

        [Fact]
        public void ValidarDatosRegistro_ConClavesDistintas_LanzaError()
        {
            var datos = CrearRegistroValido();
            datos.ConfirmacionClave = "Clave999";

            var error = Assert.Throws<Exception>(() => CuentaAccesoManager.ValidarDatosRegistro(datos));

            Assert.Equal("Las contraseñas no coinciden.", error.Message);
        }

        private static RegistroCuenta CrearRegistroValido()
        {
            return new RegistroCuenta
            {
                TipoDocumento = TipoDocumento.Cedula,
                Identificacion = "112345678",
                Nombre = "Persona de Prueba",
                Correo = "persona@correo.com",
                Rol = RolSistema.Propietario,
                Clave = "Clave123",
                ConfirmacionClave = "Clave123"
            };
        }
    }
}
