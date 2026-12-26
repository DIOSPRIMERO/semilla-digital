using DataAccess.Crud;
using DTO;

namespace AppLogic
{
    public class UsuarioManager
    {
        public const string MensajeCredencialesInvalidas = "Credenciales inválidas";
        public const string MensajeCuentaInactiva = "La cuenta no está activa";
        public const string MensajePendienteAprobacion = "Su cuenta está pendiente de aprobación. Un administrador debe revisarla antes de que pueda ingresar.";
        public const string MensajePendienteVerificacion = "Verifique su correo con el código que le enviamos antes de iniciar sesión.";

        public CuentaAcceso? GetUserByEmail(string email)
        {
            var crud = new CuentaAccesoCrud();
            return crud.ObtenerPorCorreo(CuentaAccesoManager.NormalizarCorreo(email));
        }

        public CuentaAcceso Login(string email, string password)
        {
            var cuenta = GetUserByEmail(email);
            // si el correo no existe se compara igual, para que la respuesta tarde lo mismo
            bool claveCorrecta = HashSeguridad.VerificarClave(password, cuenta?.ClaveHash ?? HashSeguridad.HashRelleno);
            if (cuenta == null || !claveCorrecta)
                throw new UnauthorizedAccessException(MensajeCredencialesInvalidas);

            // la clave ya se comprobó: se puede decir por qué no entra
            if (cuenta.Estado != EstadoCuenta.Activa)
                throw new UnauthorizedAccessException(cuenta.Estado switch
                {
                    EstadoCuenta.PendienteAprobacion => MensajePendienteAprobacion,
                    EstadoCuenta.PendienteVerificacion => MensajePendienteVerificacion,
                    _ => MensajeCuentaInactiva
                });

            return cuenta;
        }
    }
}