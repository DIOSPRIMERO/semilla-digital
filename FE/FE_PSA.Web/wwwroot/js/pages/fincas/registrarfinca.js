// registro de finca (dueño): asistente de 3 pasos
// el envío va a /Fincas/Registrar, que lo reenvía a api/Finca/EnviarDeclaracion con la cuenta de la sesión
// modo reenvío: /Fincas/Registrar?reenvio=<id> corrige una finca rechazada con los datos del último envío

const REGISTRO_LIMITES = { latMin: 8.0, latMax: 11.3, lngMin: -86.0, lngMax: -82.5 };
// límites de las columnas de DeclaracionDueno y del API
const REGISTRO_HECTAREAS_MAX = 99999999.9999;   // DECIMAL(12,4)
const REGISTRO_HECTAREAS_DECIMALES = 4;
const REGISTRO_NACIENTES_MAX = 999;
const REGISTRO_LARGO_VEGETACION_OTRA = 200;

function RegistroFinca() {
    let pasoActual = 1;
    let idReenvio = null;   // finca rechazada que se corrige
    let enviando = false;

    const ubicacion = new UbicacionFinca(REGISTRO_LIMITES);
    const cargaFotos = new CargaFotos('#cargaFotos', { nombreFinca: () => $('#txtNombre').val() });

    // el valor de superficie y vegetación es el código que espera el API
    this.cargarOpciones = async () => {
        const catalogos = await obtenerCatalogos();
        llenarCatalogo('#ddSuperficie', catalogos || [], 'Superficie', 'Seleccione el tipo de superficie', true);
        llenarCatalogo('#ddVegetacion', catalogos || [], 'Vegetacion', 'Seleccione el tipo de vegetación', true);
        llenarCatalogo('#ddUsoSuelo', catalogos || [], 'UsoSuelo', 'Seleccione el uso de suelo', false);
        if (!catalogos) this.mostrarErrores([{ id: null, msg: 'No se pudieron cargar las opciones del formulario. Recargue la página.' }]);
    };

    this.iniciarVista = () => {
        // ubicación: mapa real, listas desde la API y sincronización entre ambos
        ubicacion.iniciarMapa();
        $('#ddProvincia').on('change', () => ubicacion.alCambiarProvincia());
        $('#ddCanton').on('change', () => ubicacion.alCambiarCanton());
        $('#ddDistrito').on('change', () => ubicacion.alCambiarDistrito());
        $('#btnReintentarUbicacion').on('click', () => ubicacion.reintentar());
        $('#txtLatitud, #txtLongitud').on('change', () => ubicacion.moverMarcadorDesdeCampos(true));

        // características: los campos dependientes aparecen solo cuando aplican
        $('input[name="nacientes"]').on('change', () => this.alternarNacientes());
        $('#ddVegetacion').on('change', () => this.alternarVegetacionOtra());

        $('#btnSiguiente').on('click', async () => {
            // al salir del campo de coordenadas se busca la ubicación; se espera antes de validar
            const boton = $('#btnSiguiente').prop('disabled', true);
            await ubicacion.esperarBusqueda();
            boton.prop('disabled', false);
            if (!this.mostrarErrores(this.validarPaso(pasoActual))) return;
            this.mostrarPaso(pasoActual + 1, true);
        });
        $('#btnAtras').on('click', () => {
            this.mostrarErrores([]);
            this.mostrarPaso(pasoActual - 1, true);
        });
        $('#frmRegistro').on('submit', (evento) => {
            evento.preventDefault();
            if (pasoActual < 3) {
                $('#btnSiguiente').trigger('click');
                return;
            }
            if (!this.mostrarErrores(this.validarPaso(3))) return;
            $('#lblNombreConfirmar').text($('#txtNombre').val().trim());
            bootstrap.Modal.getOrCreateInstance('#mdlConfirmar').show();
        });
        $('#btnConfirmarEnvio').on('click', () => this.enviarSolicitud());

        this.mostrarPaso(1, false);
        // el reenvío selecciona la ubicación y las listas, por eso espera ambas
        Promise.all([this.cargarOpciones(), ubicacion.cargarProvincias()]).then(() => this.cargarReenvio());
    };

    this.alternarNacientes = () => {
        const hay = $('input[name="nacientes"]:checked').val() === 'si';
        $('#divCantidadNacientes').toggleClass('d-none', !hay);
        if (!hay) $('#txtNacientes').val('').removeClass('is-invalid');
    };

    this.alternarVegetacionOtra = () => {
        const otra = $('#ddVegetacion').val() === 'Otra';
        $('#divVegetacionOtra').toggleClass('d-none', !otra);
        if (!otra) $('#txtVegetacionOtra').val('').removeClass('is-invalid');
    };

    // cantidad de decimales escritos, sin depender del redondeo de parseFloat
    const decimales = (texto) => (String(texto).split('.')[1] || '').length;

    // pasos
    this.mostrarPaso = (paso, enfocar) => {
        pasoActual = paso;
        $('section[data-paso]').each((_, seccion) => $(seccion).toggleClass('d-none', Number(seccion.dataset.paso) !== paso));
        $('#olPasos li').each((_, item) => {
            const numero = Number(item.dataset.paso);
            $(item)
                .toggleClass('asistente-pasos__item--activo', numero === paso)
                .toggleClass('asistente-pasos__item--completo', numero < paso)
                .attr('aria-current', numero === paso ? 'step' : null);
        });
        $('#btnAtras').toggleClass('d-none', paso === 1);
        $('#btnSiguiente').toggleClass('d-none', paso === 3);
        $('#btnEnviar').toggleClass('d-none', paso !== 3);
        if (enfocar) $('section[data-paso="' + paso + '"] h2').attr('tabindex', -1).trigger('focus');
        if (paso === 1) ubicacion.refrescar();
    };

    // validaciones
    this.validarPaso = (paso) => {
        const errores = [];
        const vacio = (id) => !String($(id).val() || '').trim();

        if (paso === 1) {
            if (vacio('#txtNombre')) errores.push({ id: '#txtNombre', msg: 'Ingresa el nombre de la finca.' });
            if (vacio('#txtDireccion')) errores.push({ id: '#txtDireccion', msg: 'Ingresa la dirección exacta de la finca.' });
            else if ($('#txtDireccion').val().trim().length > 300) errores.push({ id: '#txtDireccion', msg: 'La dirección exacta no puede superar los 300 caracteres.' });
            if (vacio('#ddProvincia')) errores.push({ id: '#ddProvincia', msg: 'Selecciona la provincia.' });
            if (vacio('#ddCanton')) errores.push({ id: '#ddCanton', msg: 'Selecciona el cantón.' });
            if (vacio('#ddDistrito')) errores.push({ id: '#ddDistrito', msg: 'Selecciona el distrito.' });
            const l = REGISTRO_LIMITES;
            const lat = parseFloat($('#txtLatitud').val());
            const lng = parseFloat($('#txtLongitud').val());
            if (!(lat >= l.latMin && lat <= l.latMax)) errores.push({ id: '#txtLatitud', msg: 'La latitud debe estar entre ' + l.latMin + ' y ' + l.latMax + '. Marca la finca en el mapa o escríbela.' });
            if (!(lng >= l.lngMin && lng <= l.lngMax)) errores.push({ id: '#txtLongitud', msg: 'La longitud debe estar entre ' + l.lngMin + ' y ' + l.lngMax + '. Marca la finca en el mapa o escríbela.' });
        }

        if (paso === 2) {
            const textoHectareas = String($('#txtHectareas').val() || '').trim();
            const hectareas = Number(textoHectareas);
            if (!textoHectareas || !(hectareas > 0)) errores.push({ id: '#txtHectareas', msg: 'Las hectáreas deben ser un número mayor a 0.' });
            else if (hectareas > REGISTRO_HECTAREAS_MAX) errores.push({ id: '#txtHectareas', msg: 'Las hectáreas no pueden superar 99 999 999,9999.' });
            else if (decimales(textoHectareas) > REGISTRO_HECTAREAS_DECIMALES) errores.push({ id: '#txtHectareas', msg: 'Las hectáreas admiten hasta ' + REGISTRO_HECTAREAS_DECIMALES + ' decimales.' });

            if (vacio('#ddSuperficie')) errores.push({ id: '#ddSuperficie', msg: 'Selecciona el tipo de superficie.' });
            if (vacio('#ddVegetacion')) errores.push({ id: '#ddVegetacion', msg: 'Selecciona el tipo de vegetación.' });
            else if ($('#ddVegetacion').val() === 'Otra') {
                const otra = String($('#txtVegetacionOtra').val() || '').trim();
                if (!otra) errores.push({ id: '#txtVegetacionOtra', msg: 'Describe el tipo de vegetación.' });
                else if (otra.length > REGISTRO_LARGO_VEGETACION_OTRA) errores.push({ id: '#txtVegetacionOtra', msg: 'La descripción de la vegetación no puede superar ' + REGISTRO_LARGO_VEGETACION_OTRA + ' caracteres.' });
            }
            if (vacio('#ddUsoSuelo')) errores.push({ id: '#ddUsoSuelo', msg: 'Selecciona el uso de suelo.' });

            if (!$('input[name="rios"]:checked').length) errores.push({ id: '#rdRioSi', msg: 'Indica si hay ríos o quebradas.' });
            if (!$('input[name="nacientes"]:checked').length) errores.push({ id: '#rdNacienteSi', msg: 'Indica si hay nacientes.' });
            else if ($('input[name="nacientes"]:checked').val() === 'si') {
                const textoNacientes = String($('#txtNacientes').val() || '').trim();
                const cantidad = Number(textoNacientes);
                if (!textoNacientes || !Number.isInteger(cantidad) || cantidad < 1 || cantidad > REGISTRO_NACIENTES_MAX)
                    errores.push({ id: '#txtNacientes', msg: 'Indica la cantidad de nacientes (número entero entre 1 y ' + REGISTRO_NACIENTES_MAX + ').' });
            }
        }

        return errores;
    };

    // devuelve true si no hay errores (el resumen y la marca de los campos están en resumenvalidacion.js)
    this.mostrarErrores = (errores) => new ResumenValidacion('#resumenValidacion').mostrar(errores);

    // datos con los nombres que espera el API (DeclaracionPropiedad)
    this.obtenerSolicitud = () => {
        const datosUbicacion = ubicacion.obtenerDatos();
        const texto = (id) => String($(id).val() || '').trim();
        const hayNacientes = $('input[name="nacientes"]:checked').val() === 'si';
        const vegetacion = $('#ddVegetacion').val();

        return {
            idPropiedad: idReenvio,
            nombre: texto('#txtNombre') || null,
            hectareas: Number(texto('#txtHectareas')),
            // DECIMAL(9,6): las coordenadas escritas a mano pueden traer más decimales
            latitud: Number(datosUbicacion.latitud.toFixed(6)),
            longitud: Number(datosUbicacion.longitud.toFixed(6)),
            direccion: texto('#txtDireccion'),
            provincia: datosUbicacion.provincia,
            canton: datosUbicacion.canton,
            distrito: datosUbicacion.distrito,
            pendienteDeclarada: $('#ddSuperficie').val(),
            tieneRiosQuebradas: $('input[name="rios"]:checked').val() === 'si',
            cantidadNacientes: hayNacientes ? Number(texto('#txtNacientes')) : 0,
            tipoVegetacion: vegetacion,
            vegetacionOtra: vegetacion === 'Otra' ? texto('#txtVegetacionOtra') : null,
            usoSuelo: $('#ddUsoSuelo').val(),
            comentarioDueno: texto('#txtComentario') || null,
            fotos: cargaFotos.obtenerFotos()
        };
    };

    // cierra la confirmación y, al terminar de cerrarse, ejecuta la acción
    const cerrarConfirmacion = (despues) => {
        $('#mdlConfirmar').one('hidden.bs.modal', despues);
        bootstrap.Modal.getOrCreateInstance('#mdlConfirmar').hide();
    };

    this.enviarSolicitud = async () => {
        if (enviando) return;

        enviando = true;
        const boton = $('#btnConfirmarEnvio').prop('disabled', true).text('Enviando...');
        const respuesta = await enviarPost('/Fincas/Registrar', this.obtenerSolicitud());
        enviando = false;
        boton.prop('disabled', false).text('Sí, enviar');

        if (respuesta.result === 'ok') {
            cerrarConfirmacion(() => bootstrap.Modal.getOrCreateInstance('#mdlExito').show());
            return;
        }

        cerrarConfirmacion(() => this.mostrarErrores([{ id: null, msg: respuesta.message || MENSAJE_SIN_CONEXION_SITIO }]));
    };

    // si la finca no se puede corregir no se muestra el formulario
    this.bloquearReenvio = (mensaje) => {
        $('#olPasos, #frmRegistro').addClass('d-none');
        $('#divAvisoReenvio')
            .text(mensaje + ' ')
            .append($('<a>', { href: $('#frmRegistro').data('url-misfincas'), text: 'Volver a Mis fincas' }))
            .removeClass('d-none');
    };

    // reenvío de una finca rechazada: carga el último envío y el motivo del rechazo
    this.cargarReenvio = async () => {
        const id = new URLSearchParams(window.location.search).get('reenvio');
        if (!id) return;
        $('#lblTituloRegistro').text('Corregir y reenviar finca');

        const [declaraciones, evaluacion, fincas] = await Promise.all([
            obtenerJson('/Fincas/ObtenerDeclaraciones?id=' + encodeURIComponent(id)),
            obtenerJson('/Fincas/ObtenerEvaluacion?id=' + encodeURIComponent(id)),
            obtenerJson('/Fincas/ListarMisFincas')
        ]);
        if (declaraciones.result !== 'ok' || fincas.result !== 'ok') {
            this.bloquearReenvio(declaraciones.result !== 'ok' ? declaraciones.message : fincas.message);
            return;
        }
        const finca = (fincas.data || []).find((f) => String(f.idPropiedad) === id);
        const datos = (declaraciones.data || [])[0];
        if (!finca || !datos || finca.estado !== 'Rechazada') {
            this.bloquearReenvio('Solo se pueden corregir las fincas rechazadas.');
            return;
        }
        idReenvio = finca.idPropiedad;

        const motivo = evaluacion.data && evaluacion.data.motivoRechazo;
        $('#divAvisoReenvio')
            .text((motivo ? 'Motivo del rechazo: ' + motivo + ' ' : '') + 'Corrige los datos y las fotografías antes de reenviar.')
            .removeClass('d-none');

        $('#txtNombre').val(finca.nombre || '');
        $('#txtDireccion').val(datos.direccion);
        await ubicacion.seleccionar(datos.provincia, datos.canton, datos.distrito);
        $('#txtLatitud').val(datos.latitud);
        $('#txtLongitud').val(datos.longitud);
        ubicacion.moverMarcadorDesdeCampos();

        $('#txtHectareas').val(datos.hectareas);
        elegirOpcion('#ddSuperficie', datos.pendienteDeclarada);
        elegirOpcion('#ddVegetacion', datos.tipoVegetacion);
        this.alternarVegetacionOtra();
        $('#txtVegetacionOtra').val(datos.vegetacionOtra || '');
        elegirOpcion('#ddUsoSuelo', datos.usoSuelo);
        $(datos.tieneRiosQuebradas ? '#rdRioSi' : '#rdRioNo').prop('checked', true);
        $(datos.cantidadNacientes > 0 ? '#rdNacienteSi' : '#rdNacienteNo').prop('checked', true);
        this.alternarNacientes();
        if (datos.cantidadNacientes > 0) $('#txtNacientes').val(datos.cantidadNacientes);
        $('#txtComentario').val(datos.comentarioDueno || '');

        // el componente de fotos usa los nombres del API
        cargaFotos.establecerFotos((datos.fotos || []).map((f) => ({
            PublicIdCloudinary: f.publicIdCloudinary, UrlSegura: f.urlSegura, NombreArchivo: f.nombreArchivo, Formato: f.formato, TamanoBytes: f.tamanoBytes
        })));
    };
}

document.addEventListener('DOMContentLoaded', () => {
    const vista = new RegistroFinca();
    vista.iniciarVista();
});
