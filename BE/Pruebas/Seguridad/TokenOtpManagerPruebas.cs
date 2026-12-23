using AppLogic;

namespace Pruebas.Seguridad
{
    // el código OTP siempre tiene 6 dígitos
    public class TokenOtpManagerPruebas
    {
        [Fact]
        public void GenerarCodigo_SiempreDevuelveSeisDigitos()
        {
            for (int i = 0; i < 1000; i++)
            {
                string codigo = TokenOtpManager.GenerarCodigo();

                Assert.Matches("^[0-9]{6}$", codigo);
            }
        }

        [Fact]
        public void SegundosVigencia_EsUnMinuto()
        {
            
            Assert.Equal(60, TokenOtpManager.SegundosVigencia);
        }
    }
}
