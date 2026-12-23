using System.Net;
using Azure;
using Azure.Communication.Email;

namespace AppLogic
{
    // manda el correo con Azure Communication Services
    public class CorreoConnector : ICorreoConnector
    {
        private const int MinutosVigenciaCodigo = 1;

        private readonly EmailClient _emailClient;
        private readonly string _remitente;

        public CorreoConnector(string cadenaConexion, string remitente)
        {
            if (string.IsNullOrWhiteSpace(cadenaConexion))
                throw new ArgumentException("Falta la cadena de conexión del servicio de correo (Correo:ConnectionString).");
            if (string.IsNullOrWhiteSpace(remitente))
                throw new ArgumentException("Falta el remitente del servicio de correo (Correo:Remitente).");

            _emailClient = new EmailClient(cadenaConexion);
            _remitente = remitente;
        }

        public Task<bool> EnviarCodigoRegistroAsync(string correo, string nombre, string codigo)
        {
            string asunto = "Código para verificar su cuenta en PSA";
            string mensaje = "Use este código para verificar su cuenta del Sistema de Pagos por Servicios Ambientales.";
            return EnviarCodigoAsync(correo, nombre, codigo, asunto, mensaje);
        }

        public Task<bool> EnviarCodigoRecuperacionAsync(string correo, string nombre, string codigo)
        {
            string asunto = "Código para recuperar su contraseña en PSA";
            string mensaje = "Recibimos una solicitud para cambiar su contraseña. Use este código para definir una nueva.";
            return EnviarCodigoAsync(correo, nombre, codigo, asunto, mensaje);
        }

        #region Metodos helpers

        private async Task<bool> EnviarCodigoAsync(string correo, string nombre, string codigo, string asunto, string mensaje)
        {
            if (string.IsNullOrWhiteSpace(correo))
                throw new ArgumentException("El correo del destinatario es obligatorio.");
            if (string.IsNullOrWhiteSpace(codigo))
                throw new ArgumentException("El código OTP es obligatorio.");

            var contenido = new EmailContent(asunto)
            {
                PlainText = CrearTextoPlano(nombre, codigo, mensaje),
                Html = CrearHtml(nombre, codigo, mensaje)
            };
            var correoSalida = new EmailMessage(_remitente, correo, contenido);

            try
            {
                EmailSendOperation operacion = await _emailClient.SendAsync(WaitUntil.Completed, correoSalida);
                return operacion.Value.Status == EmailSendStatus.Succeeded;
            }
            catch (RequestFailedException)
            {
                // el manager decide qué mensaje mostrar
                return false;
            }
        }

        private static string CrearTextoPlano(string nombre, string codigo, string mensaje)
        {
            return $"Hola {nombre},\n\n{mensaje}\n\nCódigo: {codigo}\n\n" +
                   $"El código vence en {MinutosVigenciaCodigo} minuto. Si usted no solicitó este código, ignore este correo.\n\n" +
                   "PSA · Sistema de Pagos por Servicios Ambientales (simulado)";
        }

        private static string CrearHtml(string nombre, string codigo, string mensaje)
        {
            string nombreSeguro = WebUtility.HtmlEncode(nombre ?? string.Empty);
            string codigoSeguro = WebUtility.HtmlEncode(codigo);
            string mensajeSeguro = WebUtility.HtmlEncode(mensaje);

            return $@"
<html>
  <body style='margin:0;padding:24px;background:#F4F5F7;font-family:Arial, sans-serif;color:#212529;'>
    <table role='presentation' width='100%' style='max-width:480px;margin:0 auto;background:#FFFFFF;border:1px solid #EAECEF;border-radius:8px;'>
      <tr>
        <td style='background:#212529;color:#FFFFFF;padding:16px 24px;font-size:18px;font-weight:bold;border-radius:8px 8px 0 0;'>PSA</td>
      </tr>
      <tr>
        <td style='padding:24px;font-size:14px;line-height:1.5;'>
          <p style='margin:0 0 12px;'>Hola {nombreSeguro},</p>
          <p style='margin:0 0 20px;'>{mensajeSeguro}</p>
          <p style='margin:0 0 20px;text-align:center;font-size:32px;font-weight:bold;letter-spacing:8px;'>{codigoSeguro}</p>
          <p style='margin:0 0 12px;color:#8A5A00;'>El código vence en {MinutosVigenciaCodigo} minuto.</p>
          <p style='margin:0;color:#6C757D;font-size:12px;'>Si usted no solicitó este código, ignore este correo.</p>
        </td>
      </tr>
      <tr>
        <td style='padding:16px 24px;color:#6C757D;font-size:12px;border-top:1px solid #EAECEF;'>PSA · Sistema de Pagos por Servicios Ambientales (simulado)</td>
      </tr>
    </table>
  </body>
</html>";
        }

        #endregion
    }
}
