// errores junto al campo, sin alert()
// si la página tiene el parcial _ResumenValidacion, los mismos errores se listan arriba del formulario (task 183)

let erroresFormulario = [];

function agregarAlResumen(selector, texto) {
    erroresFormulario.push({ id: selector, msg: texto });
    const resumen = document.querySelector('#resumenValidacion');
    if (!resumen || typeof ResumenValidacion === 'undefined') return;
    new ResumenValidacion('#resumenValidacion').mostrar(erroresFormulario);
}

function mostrarErrorCampo(idCampo, texto) {
    const campo = $('#' + idCampo);
    campo.addClass('is-invalid').attr('aria-invalid', 'true');
    $('#lblError' + idCampo.replace(/^[a-z]+/, '')).text(texto);
    agregarAlResumen('#' + idCampo, texto);
}

// para grupos de radios: idGrupo es el div que los contiene
function mostrarErrorGrupo(idGrupo, nombreError, texto) {
    $('#' + idGrupo).addClass('grupo-opciones--invalido').find('input').attr('aria-invalid', 'true');
    $('#lblError' + nombreError).text(texto);
    agregarAlResumen('#' + idGrupo + ' input', texto);
}

function limpiarErrores(idFormulario) {
    const formulario = $('#' + idFormulario);
    formulario.find('.is-invalid').removeClass('is-invalid');
    formulario.find('[aria-invalid]').removeAttr('aria-invalid');
    formulario.find('.grupo-opciones--invalido').removeClass('grupo-opciones--invalido');
    formulario.find('.mensaje-error').text('');
    erroresFormulario = [];
    formulario.find('#resumenValidacion').prop('hidden', true).find('ul').empty();
    ocultarMensaje();
}

// tipo: success, danger o info
function mostrarMensaje(texto, tipo) {
    $('#divMensajes')
        .removeClass('d-none alert-success alert-danger alert-info')
        .addClass('alert-' + tipo)
        .text(texto);
}

function ocultarMensaje() {
    $('#divMensajes').addClass('d-none').text('');
}

// mismas reglas que el backend
const LARGO_MINIMO_CLAVE = 8;
const MENSAJE_POLITICA_CLAVE = 'La contraseña debe tener al menos 8 caracteres, con una mayúscula, una minúscula y un número.';
const MENSAJE_SIN_CONEXION = 'No se pudo conectar con el servidor. Intente de nuevo en unos minutos.';

function cumplePoliticaClave(clave) {
    return clave.length >= LARGO_MINIMO_CLAVE && /[A-ZÁÉÍÓÚÑ]/.test(clave) && /[a-záéíóúñ]/.test(clave) && /[0-9]/.test(clave);
}

function esCorreoValido(correo) {
    return /^[^@\s]+@[^@\s]+\.[^@\s]+$/.test(correo) && correo.length <= 254;
}
