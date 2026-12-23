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
        private readonly TokenAcceso _tokens;

        public UsuarioController(TokenAcceso tokens)
        {
            _tokens = tokens;
        }

        [HttpPost("login")]
        public IActionResult Login([FromBody] LoginRequest request)
        {
            try
            {
                var manager = new UsuarioManager();
                var cuenta = manager.Login(request.Email, request.Password);

                return Ok(CrearRespuesta(cuenta, _tokens.Generar(cuenta)));
            }
            catch (UnauthorizedAccessException ex)
            {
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