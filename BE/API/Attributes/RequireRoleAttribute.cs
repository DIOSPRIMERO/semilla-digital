using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System;
using System.Linq;

namespace API.Attributes
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public class RequireRoleAttribute : Attribute, IAuthorizationFilter
    {
        private readonly int[] _rolesPermitidos;

        public RequireRoleAttribute(params int[] rolesPermitidos)
        {
            _rolesPermitidos = rolesPermitidos;
        }

        public void OnAuthorization(AuthorizationFilterContext context)
        {
            if (!context.HttpContext.Request.Headers.TryGetValue("X-Rol-Id", out var rolHeader) ||
                !int.TryParse(rolHeader.FirstOrDefault(), out int rolUsuario))
            {
                context.Result = new ObjectResult(new { message = "Acceso denegado: Se requiere especificar el rol del usuario (Encabezado X-Rol-Id)." })
                {
                    StatusCode = 401
                };
                return;
            }

            if (!_rolesPermitidos.Contains(rolUsuario))
            {
                context.Result = new ObjectResult(new { message = "Acceso restringido: Tu rol no tiene permisos para ejecutar esta acción." })
                {
                    StatusCode = 403
                };
            }
        }
    }
}