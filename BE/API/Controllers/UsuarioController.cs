using API.Services;
using API.Attributes;
using API.Seguridad;
using AppLogic;
using DTO;
using Microsoft.AspNetCore.Mvc;
using System;

namespace API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UsuarioController : ControllerBase
    {
        private const string MensajeBloqueo = "Demasiados intentos fallidos. Espere 15 minutos o recupere su contraseña.";

        private readonly TokenAcceso _tokens;
        private readonly ControlIntentos _intentos;

        public UsuarioController(TokenAcceso tokens, ControlIntentos intentos)
        {
            _tokens = tokens;
            _intentos = intentos;
        }

        [HttpPost("login")]
        public IActionResult Login([FromBody] LoginRequest request)
        {
            if (_intentos.EstaBloqueado(request.Email))
                return StatusCode(StatusCodes.Status429TooManyRequests, new { message = MensajeBloqueo });

            try
            {
                var manager = new UsuarioManager();
                var cuenta = manager.Login(request.Email, request.Password);
                _intentos.Reiniciar(request.Email);

                return Ok(CrearRespuesta(cuenta, _tokens.Generar(cuenta)));
            }
            catch (UnauthorizedAccessException ex)
            {
                _intentos.RegistrarFallo(request.Email);
                return Unauthorized(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = MensajeError.Para(ex) });
            }
        }

        [HttpPost("logout")]
        [RequireRole((int)RolEnum.Administrador, (int)RolEnum.Dueno, (int)RolEnum.Ingeniero)]
        public IActionResult Logout([FromBody] LogoutRequest request)
        {
            try
            {
                if (request == null || request.UsuarioId <= 0)
                {
                    return BadRequest(new { message = "Identificador de usuario inválido" });
                }

                return Ok(new { message = "Cierre de sesión exitoso" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = MensajeError.Para(ex) });
            }
        }

        // nunca incluye ClaveHash
        private static object CrearRespuesta(CuentaAcceso cuenta, string? token = null)
        {
            return new
            {
                id = cuenta.Id,
                rolId = cuenta.IdRol,
                email = cuenta.Correo,
                nombre = cuenta.Nombre,
                apellidos = string.Empty,
                estado = cuenta.Estado,
                token
            };
        }
    }

    public class LoginRequest
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    public class LogoutRequest
    {
        public int UsuarioId { get; set; }
    }
}