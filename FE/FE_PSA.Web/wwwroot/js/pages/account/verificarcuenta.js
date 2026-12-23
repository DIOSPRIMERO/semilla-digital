// verificación de la cuenta
const SEGUNDOS_VIGENCIA_CODIGO = 60;

function VerificarCuenta() {
    let temporizador = null;

    this.iniciarVista = () => {
        const correo = sessionStorage['correoVerificacion'];
        if (correo) {
            $('#txtCorreo').val(correo).prop('readonly', true);
        }

        $('#frmVerificarCuenta').on('submit', (evento) => {
            evento.preventDefault();
            this.verificarCodigo();
        });
        $('#btnSolicitarCodigo').on('click', () => this.reenviarCodigo());

        // solo números
        $('#txtCodigo').on('input', function () {
            $(this).val($(this).val().replace(/[^0-9]/g, ''));
        });

        this.iniciarTemporizador();
    };

    // cuenta regresiva de 1 minuto, pero el que decide si venció es el backend
    this.iniciarTemporizador = () => {
        let segundosRestantes = SEGUNDOS_VIGENCIA_CODIGO;
        clearInterval(temporizador);
        $('#lblTiempoRestante').removeClass('mensaje-error').text('El código vence en ' + segundosRestantes + ' segundos.');

        temporizador = setInterval(() => {
            segundosRestantes--;
            if (segundosRestantes > 0) {
                $('#lblTiempoRestante').text('El código vence en ' + segundosRestantes + ' segundos.');
            } else {
                clearInterval(temporizador);
                $('#lblTiempoRestante').addClass('mensaje-error').text('El código venció. Solicite uno nuevo.');
            }
        }, 1000);
    };

    this.validarFormulario = (verificacionCodigo) => {
        let esValido = true;
        if (!esCorreoValido(verificacionCodigo.correo)) {
            mostrarErrorCampo('txtCorreo', 'Ingrese el correo con el que se registró.');
            esValido = false;
        }
        if (!/^[0-9]{6}$/.test(verificacionCodigo.codigo)) {
            mostrarErrorCampo('txtCodigo', 'El código tiene 6 dígitos.');
            esValido = false;
        }
        return esValido;
    };

    this.verificarCodigo = () => {
        limpiarErrores('frmVerificarCuenta');

        const verificacionCodigo = {};
        verificacionCodigo.correo = $('#txtCorreo').val().trim().toLowerCase();
        verificacionCodigo.codigo = $('#txtCodigo').val().trim();

        if (!this.validarFormulario(verificacionCodigo)) {
            return;
        }

        $('#btnVerificar').prop('disabled', true);

        $.ajax({
            url: API_URL_BASE + '/api/Seguridad/VerificarCuenta',
            method: 'POST',
            dataType: 'json',
            contentType: 'application/json;charset=utf-8',
            data: JSON.stringify(verificacionCodigo)
        }).done((response) => {
            if (response.result === 'ok') {
                clearInterval(temporizador);
                sessionStorage.removeItem('correoVerificacion');
                mostrarMensaje(response.message, 'success');
                $('#frmVerificarCuenta').addClass('d-none');
                $('#lnkIniciarSesion').removeClass('d-none');
            } else {
                // código incorrecto, vencido o usado
                mostrarErrorCampo('txtCodigo', response.message);
                if (response.message.includes('venció')) {
                    // si el backend dice que venció, el contador también
                    clearInterval(temporizador);
                    $('#lblTiempoRestante').addClass('mensaje-error').text('El código venció. Solicite uno nuevo.');
                }
                $('#btnVerificar').prop('disabled', false);
            }
        }).fail((error) => {
            console.error('Error al verificar el código', error);
            mostrarMensaje(MENSAJE_SIN_CONEXION, 'danger');
            $('#btnVerificar').prop('disabled', false);
        });
    };

    // pide otro código y el anterior deja de servir
    this.reenviarCodigo = () => {
        limpiarErrores('frmVerificarCuenta');

        const solicitudCodigo = {};
        solicitudCodigo.correo = $('#txtCorreo').val().trim().toLowerCase();

        if (!esCorreoValido(solicitudCodigo.correo)) {
            mostrarErrorCampo('txtCorreo', 'Ingrese el correo con el que se registró.');
            return;
        }

        $('#btnSolicitarCodigo').prop('disabled', true);

        $.ajax({
            url: API_URL_BASE + '/api/Seguridad/ReenviarCodigo',
            method: 'POST',
            dataType: 'json',
            contentType: 'application/json;charset=utf-8',
            data: JSON.stringify(solicitudCodigo)
        }).done((response) => {
            mostrarMensaje(response.message, response.result === 'ok' ? 'info' : 'danger');
            if (response.result === 'ok') {
                $('#txtCodigo').val('').trigger('focus');
                this.iniciarTemporizador();
            }
        }).fail((error) => {
            console.error('Error al reenviar el código', error);
            mostrarMensaje(MENSAJE_SIN_CONEXION, 'danger');
        }).always(() => {
            $('#btnSolicitarCodigo').prop('disabled', false);
        });
    };
}

document.addEventListener('DOMContentLoaded', () => {
    const vista = new VerificarCuenta();
    vista.iniciarVista();
});
