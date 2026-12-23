// registro de cuenta

// mismas reglas que el backend (S1.11): formato por tipo de documento
const FORMATOS_DOCUMENTO = {
    Cedula: { regla: /^[1-9]\d{8}$/, ejemplo: '102340567', ayuda: '9 dígitos, sin guiones. Ejemplo: 102340567.', error: 'La cédula debe tener 9 dígitos, por ejemplo 102340567.' },
    DIMEX: { regla: /^[1-9]\d{10,11}$/, ejemplo: '155812345678', ayuda: '11 o 12 dígitos, sin guiones.', error: 'El DIMEX debe tener 11 o 12 dígitos, sin guiones.' },
    Pasaporte: { regla: /^[A-Z0-9]{6,20}$/, ejemplo: 'C01234567', ayuda: 'De 6 a 20 letras o números.', error: 'El pasaporte debe tener de 6 a 20 letras o números.' }
};

// sin espacios ni guiones y en mayúscula, igual que el backend
function normalizarIdentificacion(texto) {
    return texto.replace(/[\s-]/g, '').toUpperCase();
}

function Registro() {

    this.iniciarVista = () => {
        $('#frmRegistro').on('submit', (evento) => {
            evento.preventDefault();
            this.enviarRegistro();
        });
        $('#selTipoDocumento').on('change', () => this.actualizarAyudaDocumento());
    };

    // la ayuda y el ejemplo cambian según el tipo elegido
    this.actualizarAyudaDocumento = () => {
        const formato = FORMATOS_DOCUMENTO[$('#selTipoDocumento').val()];
        $('#lblAyudaIdentificacion').text(formato ? formato.ayuda : 'Primero seleccione el tipo de documento.');
        $('#txtIdentificacion').attr('placeholder', formato ? formato.ejemplo : '');
    };

    this.obtenerDatosFormulario = () => {
        const registroCuenta = {};
        registroCuenta.tipoDocumento = $('#selTipoDocumento').val() || '';
        registroCuenta.identificacion = normalizarIdentificacion($('#txtIdentificacion').val());
        registroCuenta.nombre = $('#txtNombre').val().trim();
        registroCuenta.correo = $('#txtCorreo').val().trim().toLowerCase();
        registroCuenta.rol = $('input[name="rol"]:checked').val() || '';
        registroCuenta.clave = $('#txtClave').val();
        registroCuenta.confirmacionClave = $('#txtConfirmacionClave').val();
        return registroCuenta;
    };

    // marca los errores y devuelve si el formulario está bien
    this.validarFormulario = (registroCuenta) => {
        let esValido = true;

        const formato = FORMATOS_DOCUMENTO[registroCuenta.tipoDocumento];
        if (!formato) {
            mostrarErrorCampo('selTipoDocumento', 'Seleccione el tipo de documento.');
            esValido = false;
        }
        if (registroCuenta.identificacion === '') {
            mostrarErrorCampo('txtIdentificacion', 'Ingrese su número de identificación.');
            esValido = false;
        } else if (formato && !formato.regla.test(registroCuenta.identificacion)) {
            mostrarErrorCampo('txtIdentificacion', formato.error);
            esValido = false;
        }
        if (registroCuenta.nombre === '') {
            mostrarErrorCampo('txtNombre', 'Ingrese su nombre completo.');
            esValido = false;
        }
        if (!esCorreoValido(registroCuenta.correo)) {
            mostrarErrorCampo('txtCorreo', 'Ingrese un correo válido, por ejemplo usuario@correo.com.');
            esValido = false;
        }
        if (registroCuenta.rol === '') {
            mostrarErrorGrupo('divTipoCuenta', 'Rol', 'Seleccione el tipo de cuenta.');
            esValido = false;
        }
        if (!cumplePoliticaClave(registroCuenta.clave)) {
            mostrarErrorCampo('txtClave', MENSAJE_POLITICA_CLAVE);
            esValido = false;
        }
        if (registroCuenta.confirmacionClave === '' || registroCuenta.confirmacionClave !== registroCuenta.clave) {
            mostrarErrorCampo('txtConfirmacionClave', 'Las contraseñas no coinciden.');
            esValido = false;
        }

        if (!esValido) {
            $('#frmRegistro [aria-invalid="true"]').first().trigger('focus');
        }
        return esValido;
    };

    this.enviarRegistro = () => {
        limpiarErrores('frmRegistro');

        const registroCuenta = this.obtenerDatosFormulario();
        if (!this.validarFormulario(registroCuenta)) {
            return;
        }

        $('#btnRegistrarse').prop('disabled', true);

        $.ajax({
            url: API_URL_BASE + '/api/Seguridad/RegistrarCuenta',
            method: 'POST',
            dataType: 'json',
            contentType: 'application/json;charset=utf-8',
            data: JSON.stringify(registroCuenta)
        }).done((response) => {
            if (response.result === 'ok') {
                sessionStorage['correoVerificacion'] = registroCuenta.correo;
                window.location = '/Account/VerificarCuenta';
                return;
            }
            // correo o identificación repetidos: el error va junto al campo
            if (response.message === 'El correo ya está en uso.') {
                mostrarErrorCampo('txtCorreo', response.message);
            } else if (response.message.startsWith('Seleccione el tipo de documento')) {
                mostrarErrorCampo('selTipoDocumento', response.message);
            } else if (response.message.startsWith('Ya existe una cuenta') || /cédula|DIMEX|pasaporte|identificación/.test(response.message)) {
                mostrarErrorCampo('txtIdentificacion', response.message);
            } else {
                mostrarMensaje(response.message, 'danger');
            }
            $('#btnRegistrarse').prop('disabled', false);
        }).fail((error) => {
            console.error('Error al registrar la cuenta', error);
            mostrarMensaje(MENSAJE_SIN_CONEXION, 'danger');
            $('#btnRegistrarse').prop('disabled', false);
        });
    };
}

document.addEventListener('DOMContentLoaded', () => {
    const vista = new Registro();
    vista.iniciarVista();
});
