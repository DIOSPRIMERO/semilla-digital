using System.Text.Json;
using System.Text.RegularExpressions;
using FE_PSA.Web.Models.Reportes;

namespace FE_PSA.Web.Services
{
    // textos del reporte de auditoría a partir de los códigos que guarda la bitácora
    public static class BitacoraTextos
    {
        private static readonly Dictionary<string, string> Acciones = new()
        {
            ["RegistrarPropiedad"] = "Registro de finca",
            ["ReenviarDeclaracion"] = "Corrección de la declaración",
            ["TomarPropiedadCola"] = "Selección de finca de la cola",
            ["AsignarPropiedadIngeniero"] = "Asignación de visita",
            ["AceptarAsignacion"] = "Aceptación de visita",
            ["DeclinarAsignacion"] = "Rechazo de visita asignada",
            ["ReasignarPropiedad"] = "Reasignación de visita",
            ["IniciarEvaluacion"] = "Inicio de evaluación",
            ["GuardarVersionTecnica"] = "Registro de evaluación técnica",
            ["RegistrarEvidenciasEvaluacion"] = "Fotografías de la evaluación",
            ["RegistrarResolucionEvaluacion"] = "Decisión de la evaluación",
            ["GenerarPlanPago"] = "Generación de plan de pago",
            ["ActivarPlanPago"] = "Activación del plan de pago",
            ["GenerarPagoMensual"] = "Generación de pago mensual simulado",
            ["CrearConfiguracionPagoInicial"] = "Configuración inicial de pagos",
            ["CambiarTarifaPorHectarea"] = "Cambio de tarifa por hectárea",
            ["CambiarBonificaciones"] = "Cambio de bonificaciones",
            ["CambiarDeducciones"] = "Cambio de deducciones",
            ["CrearCuenta"] = "Creación de cuenta",
            ["VerificarRegistro"] = "Verificación de cuenta",
            ["RecuperarContrasena"] = "Recuperación de contraseña",
            ["CrearUsuario"] = "Creación de usuario",
            ["ModificarUsuario"] = "Modificación de usuario",
            ["DesactivarUsuario"] = "Desactivación de usuario",
            ["ActivarUsuario"] = "Activación de usuario",
            ["AprobarUsuario"] = "Aprobación de cuenta de ingeniero",
            ["RechazarUsuario"] = "Rechazo de cuenta de ingeniero",
            ["AsignarRol"] = "Cambio de rol",
            ["AgregarItemCatalogo"] = "Nuevo ítem de catálogo",
            ["EditarItemCatalogo"] = "Edición de ítem de catálogo",
            ["ActivarItemCatalogo"] = "Activación de ítem de catálogo",
            ["DesactivarItemCatalogo"] = "Desactivación de ítem de catálogo"
        };

        private static readonly Dictionary<string, string> Roles = new()
        {
            ["Propietario"] = "Propietario",
            ["IngenieroForestal"] = "Ingeniero forestal",
            ["Administrador"] = "Administrador"
        };

        // acciones sin texto propio: "CambiarTarifaHectarea" queda "Cambiar tarifa hectarea"
        public static string Accion(string codigo)
        {
            if (Acciones.TryGetValue(codigo, out var texto))
                return texto;
            var palabras = Regex.Replace(codigo, "(?<!^)([A-Z])", " $1").ToLowerInvariant();
            return palabras.Length == 0 ? codigo : char.ToUpperInvariant(palabras[0]) + palabras[1..];
        }

        // la decisión muestra si la finca se aprobó o se rechazó
        public static string Accion(RegistroBitacoraApi registro)
        {
            if (registro.Accion == "RegistrarResolucionEvaluacion")
            {
                var resultado = LeerTexto(registro.ValorNuevo, "Resultado");
                if (resultado is "Aprobada" or "Rechazada")
                    return $"Decisión: finca {resultado.ToLowerInvariant()}";
            }
            return Accion(registro.Accion);
        }

        public static string Rol(string nombre) => Roles.TryGetValue(nombre, out var texto) ? texto : nombre;

        // la finca o el dato afectado (PBI 46 CA2)
        public static string Entidad(RegistroBitacoraApi registro)
        {
            if (registro.IdPropiedad.HasValue)
                return $"Finca {registro.IdPropiedad}";
            return registro.TipoEntidadAfectada switch
            {
                "CuentaAcceso" => registro.NombreCuentaAfectada ?? $"Cuenta {registro.IdentificadorAfectado}",
                "ConfiguracionPago" => "Parámetros de pago",
                "CatalogoItem" => LeerTexto(registro.ValorNuevo, "Descripcion") ?? "Catálogos",
                _ => registro.IdentificadorAfectado.HasValue
                    ? $"{registro.TipoEntidadAfectada} {registro.IdentificadorAfectado}"
                    : registro.TipoEntidadAfectada
            };
        }

        // los valores se guardan como JSON o como texto; si no es JSON, no hay propiedad que leer
        private static string? LeerTexto(string? json, string propiedad)
        {
            if (string.IsNullOrWhiteSpace(json) || !json.TrimStart().StartsWith('{'))
                return null;
            try
            {
                using var documento = JsonDocument.Parse(json);
                return documento.RootElement.TryGetProperty(propiedad, out var valor) && valor.ValueKind == JsonValueKind.String
                    ? valor.GetString()
                    : null;
            }
            catch (JsonException)
            {
                return null;
            }
        }
    }
}
