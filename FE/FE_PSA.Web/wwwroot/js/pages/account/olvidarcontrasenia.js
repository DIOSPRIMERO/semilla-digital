// recuperar contraseña, paso 1: pedir el código
function OlvidarContrasenia() {

    this.iniciarVista = () => {
        $('#frmOlvidarContrasenia').on('submit', (evento) => {
            evento.preventDefault();
            this.solicitarCodigo();
        });
    };

    // mismo mensaje exista o no la cuenta
    this.solicitarCodigo = () => {
        limpiarErrores('frmOlvidarContrasenia');

        const solicitudCodigo = {};
        solicitudCodigo.correo = $('#txtCorreo').val().trim().toLowerCase();

        if (!esCorreoValido(solicitudCodigo.correo)) {
            mostrarErrorCampo('txtCorreo', 'Ingrese un correo válido, por ejemplo usuario@correo.com.');
            $('#txtCorreo').trigger('focus');
            return;
        }

        $('#btnEnviarToken').prop('disabled', true);

        $.ajax({
            url: API_URL_BASE + '/api/Seguridad/SolicitarRecuperacion',
            method: 'POST',
            dataType: 'json',
            contentType: 'application/json;charset=utf-8',
            data: JSON.stringify(solicitudCodigo)
        }).done((response) => {
            if (response.result === 'ok') {
                sessionStorage['correoRecuperacion'] = solicitudCodigo.correo;
                sessionStorage['mensajeRecuperacion'] = response.message;
                window.location = '/Account/ValidarToken';
                return;
            }
            mostrarMensaje(response.message, 'danger');
            $('#btnEnviarToken').prop('disabled', false);
        }).fail((error) => {
            console.error('Error al solicitar el código', error);
            mostrarMensaje(MENSAJE_SIN_CONEXION, 'danger');
            $('#btnEnviarToken').prop('disabled', false);
        });
    };
}

document.addEventListener('DOMContentLoaded', () => {
    const vista = new OlvidarContrasenia();
    vista.iniciarVista();
});
