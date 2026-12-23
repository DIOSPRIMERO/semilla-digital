// parámetros de pago: el id de cada campo es el nombre que usa el API
function Parametros() {
    const self = this;
    const ETIQUETAS = {
        tarifaPorHectarea: 'Pago base por hectárea', topeBonificacionPct: 'Tope de bonificaciones',
        bonificacionBosquePrimarioPct: 'Bosque primario', bonificacionBosqueSecundarioPct: 'Bosque secundario',
        bonificacionPlantacionPct: 'Plantación forestal', bonificacionRiosQuebradasPct: 'Ríos o quebradas',
        bonificacionPorNacientePct: 'Por cada naciente', bonificacionPendienteInclinadaPct: 'Pendiente inclinada',
        bonificacionPendienteMuyInclinadaPct: 'Pendiente muy inclinada',
        deduccionPlataformaPct: 'Deducción de la plataforma', deduccionIngenieroPct: 'Deducción del ingeniero'
    };
    const CAMPOS = Object.keys(ETIQUETAS);
    let vigente = null;

    function mostrarValores() {
        CAMPOS.forEach(function (c) { $('#' + c).val(vigente ? vigente[c] : ''); });
        $('[data-err]').addClass('d-none');
        new ResumenValidacion('#resumenValidacion').limpiar();
    }

    function pintarHistorial(historial) {
        $('#vacioHistorial').toggleClass('d-none', historial.length > 0);
        $('#cuerpoHistorial').html(historial.map(function (h) {
            return '<tr><td>' + escaparHtml(h.fecha) + '</td><td>' + escaparHtml(h.usuario) + '</td><td>' +
                escaparHtml(h.parametro) + '</td><td>' + escaparHtml(h.antes) + '</td><td>' + escaparHtml(h.despues) + '</td></tr>';
        }).join(''));
    }

    // el resumen y la marca de los campos vienen de resumenvalidacion.js; el mensaje junto al campo sigue en data-err
    function validar() {
        const errores = [];
        const agregar = function (campo, msg) {
            $('[data-err="' + campo + '"]').removeClass('d-none');
            errores.push({ id: '#' + campo, msg: ETIQUETAS[campo] + ': ' + msg });
        };
        $('[data-err]').addClass('d-none');
        CAMPOS.forEach(function (c) {
            const texto = $('#' + c).val().trim();
            const n = Number(texto);
            const esTarifa = c === 'tarifaPorHectarea';
            if (texto === '' || isNaN(n) || (esTarifa ? n <= 0 : n < 0 || n > 100))
                agregar(c, esTarifa ? 'ingresa un monto mayor que cero.' : 'ingresa un porcentaje entre 0 y 100.');
            else if ((texto.split('.')[1] || '').length > 4)
                agregar(c, 'usa como máximo cuatro decimales.');
        });
        if (errores.length === 0 && Number($('#deduccionPlataformaPct').val()) + Number($('#deduccionIngenieroPct').val()) > 100)
            errores.push({ id: '#deduccionPlataformaPct', msg: 'Las deducciones no pueden sumar más de 100 %.' });
        return new ResumenValidacion('#resumenValidacion').mostrar(errores);
    }

    this.cargar = async function () {
        const respuesta = await obtenerJson('/Configuracion/DatosParametros');
        if (respuesta.result !== 'ok') {
            mostrarMensaje(respuesta.message, 'danger');
            $('#frmParametros :input').prop('disabled', true);
            return;
        }
        vigente = respuesta.data.vigente;
        mostrarValores();
        pintarHistorial(respuesta.data.historial);
    };

    async function guardar() {
        const datos = { id: vigente.id };
        CAMPOS.forEach(function (c) { datos[c] = Number($('#' + c).val()); });
        const boton = $('#frmParametros [type="submit"]').prop('disabled', true);
        const respuesta = await enviarPost('/Configuracion/GuardarParametros', datos);
        boton.prop('disabled', false);
        mostrarMensaje(respuesta.message, respuesta.result === 'ok' ? 'success' : 'danger');
        window.scrollTo(0, 0);
        if (respuesta.result === 'ok') await self.cargar();
    }

    this.init = function () {
        $('#frmParametros').on('submit', function (e) {
            e.preventDefault();
            ocultarMensaje();
            if (validar()) bootstrap.Modal.getOrCreateInstance('#mdlConfirmar').show();
        });
        $('#btnConfirmar').on('click', function () {
            bootstrap.Modal.getOrCreateInstance('#mdlConfirmar').hide();
            guardar();
        });
        $('#btnRestablecer').on('click', function () { ocultarMensaje(); mostrarValores(); });
        self.cargar();
    };
}
$(function () { new Parametros().init(); });
