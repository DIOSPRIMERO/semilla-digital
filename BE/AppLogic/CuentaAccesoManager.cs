using System.Text.RegularExpressions;
using DataAccess.Crud;
using DTO;
using Microsoft.Data.SqlClient;

namespace AppLogic
{
    // registro con código OTP y recuperación de contraseña
    public class CuentaAccesoManager : ICuentaAccesoManager
    {
        public const string MensajePoliticaClave =
            "La contraseña debe tener al menos 8 caracteres, con una mayúscula, una minúscula y un número.";
        public const string MensajeRecuperacion =
            "Si el correo está registrado, le enviamos un código para recuperar su contraseña. Vence en 1 minuto.";
        public const string MensajeCorreoRegistrado = "El correo ya está en uso.";
        public const string MensajeDuplicado = "Ya existe una cuenta con ese correo o esa identificación.";
        public const string MensajeRolInvalido = "Seleccione el tipo de cuenta: propietario o ingeniero forestal.";
        public const string MensajeRegistroIngenieroNoDisponible =
            "El registro de ingenieros forestales todavía no está habilitado en la base de datos.";
        public const string MensajeTipoDocumentoInvalido = "Seleccione el tipo de documento: cédula, DIMEX o pasaporte.";
        public const string MensajeTipoDocumentoNoDisponible =
            "El registro con tipo de documento todavía no está habilitado en la base de datos.";

        // 2812 = el procedimiento no existe
        private const int ErrorProcedimientoInexistente = 2812;
        // 8144 = el procedimiento no recibe ese parámetro (falta la propuesta 11 en la base)
        private const int ErrorParametroDeMas = 8144;

        // largos máximos de las columnas de CuentaAcceso
        private const int LargoMaximoIdentificacion = 30;
        private const int LargoMaximoNombre = 150;
        private const int LargoMaximoCorreo = 254;
        private const int LargoMinimoClave = 8;
        private const int LargoMaximoClave = 128;
        private static readonly Regex FormatoCorreo = new Regex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

        // formatos de Costa Rica: cédula 9 dígitos, DIMEX 11 o 12, sin cero al inicio; pasaporte 6 a 20 letras o números
        private static readonly Regex FormatoCedula = new Regex(@"^[1-9]\d{8}$", RegexOptions.Compiled);
        private static readonly Regex FormatoDimex = new Regex(@"^[1-9]\d{10,11}$", RegexOptions.Compiled);
        private static readonly Regex FormatoPasaporte = new Regex(@"^[A-Z0-9]{6,20}$", RegexOptions.Compiled);

        private readonly ITokenOtpManager _tokenOtpManager;

        public CuentaAccesoManager(ITokenOtpManager tokenOtpManager)
        {
            _tokenOtpManager = tokenOtpManager;
        }

        #region Registro (PBI 35)

        public async Task<string> RegistrarCuentaAsync(RegistroCuenta datos)
        {
            ValidarDatosRegistro(datos);

            string correo = NormalizarCorreo(datos.Correo);
            var cuentaAccesoCrud = new CuentaAccesoCrud();

            // correo repetido
            if (cuentaAccesoCrud.ObtenerPorCorreo(correo) != null)
                throw new Exception(MensajeCorreoRegistrado);

            var cuenta = new CuentaAcceso
            {
                TipoDocumento = datos.TipoDocumento,
                Identificacion = NormalizarIdentificacion(datos.Identificacion),
                Nombre = datos.Nombre.Trim(),
                Correo = correo,
                NombreRol = datos.Rol,
                ClaveHash = HashSeguridad.GenerarClave(datos.Clave)
            };

            try
            {
                cuenta.Id = datos.Rol == RolSistema.IngenieroForestal
                    ? cuentaAccesoCrud.CrearIngenieroForestal(cuenta)
                    : cuentaAccesoCrud.CrearPropietario(cuenta);
            }
            catch (SqlException ex) when (ex.Number == 50006)
            {
                throw new Exception(MensajeDuplicado);  // identificación repetida
            }
            catch (SqlException ex) when (ex.Number == ErrorProcedimientoInexistente)
            {
                throw new Exception(MensajeRegistroIngenieroNoDisponible);  // falta la propuesta 04 en la base
            }
            catch (SqlException ex) when (ex.Number == ErrorParametroDeMas)
            {
                throw new Exception(MensajeTipoDocumentoNoDisponible);  // falta la propuesta 11 en la base
            }

            await _tokenOtpManager.EnviarCodigoAsync(cuenta, PropositoOtp.VerificarRegistro);

            return $"Le enviamos un código de 6 dígitos a {correo}. Vence en 1 minuto.";
        }

        public string VerificarCuenta(VerificacionCodigo datos)
        {
            var cuentaAccesoCrud = new CuentaAccesoCrud();
            CuentaAcceso? cuenta = cuentaAccesoCrud.ObtenerPorCorreo(NormalizarCorreo(datos.Correo));

            if (cuenta == null)
                throw new Exception(TokenOtpManager.MensajeCodigoInvalido);

            // si el código está bien la base activa la cuenta
            // o la deja pendiente de aprobación si es ingeniero
            _tokenOtpManager.ConfirmarCodigo(cuenta, datos.Codigo, PropositoOtp.VerificarRegistro, null);

            if (cuenta.NombreRol == RolSistema.IngenieroForestal)
                return "Su correo quedó verificado. Su cuenta está pendiente de aprobación del administrador.";

            return "Su cuenta quedó activa. Ya puede iniciar sesión.";
        }

        public async Task<string> ReenviarCodigoRegistroAsync(SolicitudCodigo datos)
        {
            var cuentaAccesoCrud = new CuentaAccesoCrud();
            CuentaAcceso? cuenta = cuentaAccesoCrud.ObtenerPorCorreo(NormalizarCorreo(datos.Correo));

            if (cuenta == null || cuenta.Estado != EstadoCuenta.PendienteVerificacion)
                throw new Exception("No hay una cuenta pendiente de verificación con ese correo.");

            // el código anterior deja de servir
            await _tokenOtpManager.EnviarCodigoAsync(cuenta, PropositoOtp.VerificarRegistro);

            return "Le enviamos un código nuevo. Vence en 1 minuto.";
        }

        #endregion

        #region Recuperación de contraseña

        public async Task<string> SolicitarRecuperacionAsync(SolicitudCodigo datos)
        {
            string correo = NormalizarCorreo(datos.Correo);
            if (!EsCorreoValido(correo))
                throw new Exception("Ingrese un correo válido.");

            var cuentaAccesoCrud = new CuentaAccesoCrud();
            CuentaAcceso? cuenta = cuentaAccesoCrud.ObtenerPorCorreo(correo);

            // solo las cuentas activas pueden recuperar
            if (cuenta != null && cuenta.Estado == EstadoCuenta.Activa)
            {
                try
                {
                    await _tokenOtpManager.EnviarCodigoAsync(cuenta, PropositoOtp.RecuperarContrasena);
                }
                catch (Exception)
                {
                    // misma respuesta exista o no el correo, aunque falle el envío
                }
            }

            return MensajeRecuperacion;
        }

        // S2.07 paso 1: revisa correo y código antes de pedir la contraseña nueva
        public string ValidarCodigoRecuperacion(VerificacionCodigo datos)
        {
            var cuentaAccesoCrud = new CuentaAccesoCrud();
            CuentaAcceso? cuenta = cuentaAccesoCrud.ObtenerPorCorreo(NormalizarCorreo(datos.Correo));

            if (cuenta == null || cuenta.Estado != EstadoCuenta.Activa)
                throw new Exception(TokenOtpManager.MensajeCodigoInvalido);

            _tokenOtpManager.ValidarCodigo(cuenta, datos.Codigo, PropositoOtp.RecuperarContrasena);

            return "El código es correcto. Ahora ingrese su nueva contraseña.";
        }

        // S2.07 paso 2: vuelve a revisar el código, valida la contraseña y la guarda
        public string RestablecerClave(RestablecimientoClave datos)
        {
            // se valida la contraseña antes de gastar el código
            if (datos.ClaveNueva != datos.ConfirmacionClave)
                throw new Exception("Las contraseñas no coinciden.");
            if (!CumplePoliticaClave(datos.ClaveNueva))
                throw new Exception(MensajePoliticaClave);

            var cuentaAccesoCrud = new CuentaAccesoCrud();
            CuentaAcceso? cuenta = cuentaAccesoCrud.ObtenerPorCorreo(NormalizarCorreo(datos.Correo));

            if (cuenta == null || cuenta.Estado != EstadoCuenta.Activa)
                throw new Exception(TokenOtpManager.MensajeCodigoInvalido);

            // solo sirve un código de recuperación; la base lo consume y guarda la clave junto
            _tokenOtpManager.ConfirmarCodigo(cuenta, datos.Codigo, PropositoOtp.RecuperarContrasena,
                HashSeguridad.GenerarClave(datos.ClaveNueva));

            return "Su contraseña se cambió. Ya puede iniciar sesión con la nueva.";
        }

        #endregion


        #region Metodos helpers

        // mínimo 8 caracteres, con mayúscula, minúscula y número
        public static bool CumplePoliticaClave(string? clave)
        {
            if (string.IsNullOrEmpty(clave) || clave.Length < LargoMinimoClave || clave.Length > LargoMaximoClave)
                return false;

            return clave.Any(char.IsUpper) && clave.Any(char.IsLower) && clave.Any(char.IsDigit);
        }

        public static bool EsCorreoValido(string? correo)
        {
            return !string.IsNullOrWhiteSpace(correo) && correo.Length <= LargoMaximoCorreo && FormatoCorreo.IsMatch(correo);
        }

        public static string NormalizarCorreo(string? correo)
        {
            return (correo ?? string.Empty).Trim().ToLowerInvariant();
        }

        // sin espacios ni guiones y en mayúscula: 1-0234-0567 queda 102340567
        public static string NormalizarIdentificacion(string? identificacion)
        {
            return Regex.Replace(identificacion ?? string.Empty, @"[\s-]", string.Empty).ToUpperInvariant();
        }

        public static bool EsTipoDocumentoValido(string? tipoDocumento)
        {
            return tipoDocumento == TipoDocumento.Cedula
                || tipoDocumento == TipoDocumento.Dimex
                || tipoDocumento == TipoDocumento.Pasaporte;
        }

        // recibe la identificación ya normalizada
        public static bool CumpleFormatoDocumento(string tipoDocumento, string identificacion)
        {
            return tipoDocumento switch
            {
                TipoDocumento.Cedula => FormatoCedula.IsMatch(identificacion),
                TipoDocumento.Dimex => FormatoDimex.IsMatch(identificacion),
                TipoDocumento.Pasaporte => FormatoPasaporte.IsMatch(identificacion),
                _ => false
            };
        }

        public static string MensajeFormatoDocumento(string tipoDocumento)
        {
            return tipoDocumento switch
            {
                TipoDocumento.Cedula => "La cédula debe tener 9 dígitos, por ejemplo 102340567.",
                TipoDocumento.Dimex => "El DIMEX debe tener 11 o 12 dígitos, sin guiones.",
                _ => "El pasaporte debe tener de 6 a 20 letras o números."
            };
        }

        // se valida aquí aunque el formulario también lo haga
        public static void ValidarDatosRegistro(RegistroCuenta datos)
        {
            if (datos == null)
                throw new Exception("Faltan los datos del registro.");
            if (!EsTipoDocumentoValido(datos.TipoDocumento))
                throw new Exception(MensajeTipoDocumentoInvalido);

            string identificacion = NormalizarIdentificacion(datos.Identificacion);
            if (identificacion.Length == 0 || identificacion.Length > LargoMaximoIdentificacion)
                throw new Exception("Ingrese su número de identificación.");
            if (!CumpleFormatoDocumento(datos.TipoDocumento, identificacion))
                throw new Exception(MensajeFormatoDocumento(datos.TipoDocumento));
            if (string.IsNullOrWhiteSpace(datos.Nombre) || datos.Nombre.Trim().Length > LargoMaximoNombre)
                throw new Exception("Ingrese su nombre completo (máximo 150 caracteres).");
            if (!EsCorreoValido(NormalizarCorreo(datos.Correo)))
                throw new Exception("Ingrese un correo válido.");
            if (datos.Rol != RolSistema.Propietario && datos.Rol != RolSistema.IngenieroForestal)
                throw new Exception(MensajeRolInvalido);
            if (!CumplePoliticaClave(datos.Clave))
                throw new Exception(MensajePoliticaClave);
            if (datos.Clave != datos.ConfirmacionClave)
                throw new Exception("Las contraseñas no coinciden.");
        }

        #endregion
    }
}
