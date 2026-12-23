// recuperar contraseña: primero se valida el código (S2.07) y después la contraseña nueva
const SEGUNDOS_VIGENCIA_CODIGO = 60;

function ValidarToken() {
    let temporizador = null;
    let codigoValidado = false;

    this.iniciarVista = () => {
        const correo = sessionStorage['correoRecuperacion'];
        if (correo) {
            $('#txtCorreo').val(correo).prop('readonly', true);
            $('#txtCodigo').trigger('focus');
        }
        const mensaje = sessionStorage['mensajeRecuperacion'];
        if (mensaje) {
            mostrarMensaje(mensaje, 'info');
            sessionStorage.removeItem('mensajeRecuperacion');
        }

        $('#frmValidarToken').on('submit', (evento) => {
            evento.preventDefault();
            if (codigoValidado) {
                this.restablecerClave();
            } else {
                this.validarCodigo();
            }
        });
        $('#btnSolicitarCodigo').on('click', () => this.solicitarCodigoNuevo());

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
                this.marcarCodigoVencido();
            }
        }, 1000);
    };

    this.marcarCodigoVencido = () => {
        clearInterval(temporizador);
        $('#lblTiempoRestante').addClass('mensaje-error').text('El código venció. Solicite uno nuevo.');
    };

    // paso 1: correo y código
    this.validarPasoCodigo = (datos) => {
        let esValido = true;
        if (!esCorreoValido(datos.correo)) {
            mostrarErrorCampo('txtCorreo', 'Ingrese el correo de su cuenta.');
            esValido = false;
        }
        if (!/^[0-9]{6}$/.test(datos.codigo)) {
            mostrarErrorCampo('txtCodigo', 'El código tiene 6 dígitos.');
            esValido = false;
        }
        if (!esValido) {
            $('#frmValidarToken [aria-invalid="true"]').first().trigger('focus');
        }
        return esValido;
    };

    // paso 2: contraseña nueva y su confirmación
    this.validarFormulario = (restablecimientoClave) => {
        let esValido = true;
        if (!cumplePoliticaClave(restablecimientoClave.claveNueva)) {
            mostrarErrorCampo('txtClaveNueva', MENSAJE_POLITICA_CLAVE);
            esValido = false;
        }
        if (restablecimientoClave.confirmacionClave === '' || restablecimientoClave.confirmacionClave !== restablecimientoClave.claveNueva) {
            mostrarErrorCampo('txtConfirmacionClave', 'Las contraseñas no coinciden.');
            esValido = false;
        }
        if (!esValido) {
            $('#frmValidarToken [aria-invalid="true"]').first().trigger('focus');
        }
        return esValido;
    };

    // muestra u oculta el paso de la contraseña
    this.mostrarPasoClave = (mostrar) => {
        codigoValidado = mostrar;
        $('#divPasoClave').toggleClass('d-none', !mostrar);
        $('#btnValidarCodigo').toggleClass('d-none', mostrar);
        $('#txtCodigo').prop('readonly', mostrar);
        if (mostrar) {
            $('#txtClaveNueva').trigger('focus');
        }
    };

    // los errores del código van junto al campo y vuelven al paso 1; lo demás arriba
    this.mostrarErrorRespuesta = (mensaje) => {
        if (mensaje.includes('código')) {
            this.mostrarPasoClave(false);
            mostrarErrorCampo('txtCodigo', mensaje);
            if (mensaje.includes('venció')) {
                this.marcarCodigoVencido();
            }
        } else {
            mostrarMensaje(mensaje, 'danger');
        }
    };

    this.validarCodigo = () => {
        limpiarErrores('frmValidarToken');

        const verificacionCodigo = {};
        verificacionCodigo.correo = $('#txtCorreo').val().trim().toLowerCase();
        verificacionCodigo.codigo = $('#txtCodigo').val().trim();

        if (!this.validarPasoCodigo(verificacionCodigo)) {
            return;
        }

        $('#btnValidarCodigo').prop('disabled', true);

        $.ajax({
            url: API_URL_BASE + '/api/Seguridad/ValidarCodigoRecuperacion',
            method: 'POST',
            dataType: 'json',
            contentType: 'application/json;charset=utf-8',
            data: JSON.stringify(verificacionCodigo)
        }).done((response) => {
            if (response.result === 'ok') {
                mostrarMensaje(response.message, 'success');
                this.mostrarPasoClave(true);
                return;
            }
            this.mostrarErrorRespuesta(response.message);
        }).fail((error) => {
            console.error('Error al validar el código', error);
            mostrarMensaje(MENSAJE_SIN_CONEXION, 'danger');
        }).always(() => {
            $('#btnValidarCodigo').prop('disabled', false);
        });
    };

    this.restablecerClave = () => {
        limpiarErrores('frmValidarToken');

        const restablecimientoClave = {};
        restablecimientoClave.correo = $('#txtCorreo').val().trim().toLowerCase();
        restablecimientoClave.codigo = $('#txtCodigo').val().trim();
        restablecimientoClave.claveNueva = $('#txtClaveNueva').val();
        restablecimientoClave.confirmacionClave = $('#txtConfirmacionClave').val();

        if (!this.validarFormulario(restablecimientoClave)) {
            return;
        }

        $('#btnRestablecerContrasena').prop('disabled', true);

        $.ajax({
            url: API_URL_BASE + '/api/Seguridad/RestablecerClave',
            method: 'POST',
            dataType: 'json',
            contentType: 'application/json;charset=utf-8',
            data: JSON.stringify(restablecimientoClave)
        }).done((response) => {
            if (response.result === 'ok') {
                clearInterval(temporizador);
                sessionStorage.removeItem('correoRecuperacion');
                mostrarMensaje(response.message, 'success');
                $('#frmValidarToken').addClass('d-none');
                $('#lnkIniciarSesion').removeClass('d-none');
                return;
            }
            this.mostrarErrorRespuesta(response.message);
            $('#btnRestablecerContrasena').prop('disabled', false);
        }).fail((error) => {
            console.error('Error al cambiar la contraseña', error);
            mostrarMensaje(MENSAJE_SIN_CONEXION, 'danger');
            $('#btnRestablecerContrasena').prop('disabled', false);
        });
    };

    // pide otro código y el anterior deja de servir
    this.solicitarCodigoNuevo = () => {
        limpiarErrores('frmValidarToken');

        const solicitudCodigo = {};
        solicitudCodigo.correo = $('#txtCorreo').val().trim().toLowerCase();

        if (!esCorreoValido(solicitudCodigo.correo)) {
            mostrarErrorCampo('txtCorreo', 'Ingrese el correo de su cuenta.');
            return;
        }

        $('#btnSolicitarCodigo').prop('disabled', true);

        $.ajax({
            url: API_URL_BASE + '/api/Seguridad/SolicitarRecuperacion',
            method: 'POST',
            dataType: 'json',
            contentType: 'application/json;charset=utf-8',
            data: JSON.stringify(solicitudCodigo)
        }).done((response) => {
            mostrarMensaje(response.message, response.result === 'ok' ? 'info' : 'danger');
            if (response.result === 'ok') {
                // con un código nuevo se vuelve al paso 1
                this.mostrarPasoClave(false);
                $('#txtCodigo').val('').trigger('focus');
                this.iniciarTemporizador();
            }
        }).fail((error) => {
            console.error('Error al pedir un código nuevo', error);
            mostrarMensaje(MENSAJE_SIN_CONEXION, 'danger');
        }).always(() => {
            $('#btnSolicitarCodigo').prop('disabled', false);
        });
    };
}

document.addEventListener('DOMContentLoaded', () => {
    const vista = new ValidarToken();
    vista.iniciarVista();
});
