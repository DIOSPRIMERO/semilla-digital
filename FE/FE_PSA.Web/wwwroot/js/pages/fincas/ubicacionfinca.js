// ubicación de la finca: mapa real (Leaflet + OpenStreetMap), división territorial (API pública)
// y sincronización entre ambos con Nominatim:
//   - marcador a listas: el código postal del punto trae provincia, cantón y distrito
//   - listas a mapa: la provincia o el cantón acercan el mapa; el distrito coloca el marcador
// la usa el registro de finca, también en modo reenvío

const UBICACION_API_URL = 'https://ubicaciones.paginasweb.cr';
const UBICACION_GEO_URL = 'https://nominatim.openstreetmap.org';
const UBICACION_GEO_PAUSA_MS = 1100;       // Nominatim permite como máximo 1 consulta por segundo
const UBICACION_CENTRO = [9.75, -84.15];   // centro aproximado de Costa Rica
const UBICACION_ZOOM_PAIS = 7;
const UBICACION_ZOOM_FINCA = 14;

function UbicacionFinca(limites) {
    let mapa = null;
    let marcador = null;
    let ultimaCarga = null;          // la consulta de listas que falló, para el botón Reintentar
    let siguienteConsultaGeo = 0;    // momento en que se puede hacer la próxima consulta a Nominatim
    let turnoGeo = 0;                // solo se aplica la respuesta de la acción más reciente

    const dentroDeLimites = (lat, lng) =>
        lat >= limites.latMin && lat <= limites.latMax && lng >= limites.lngMin && lng <= limites.lngMax;

    // #region listas de provincia, cantón y distrito

    // value = nombre (es lo que se guarda); data-codigo = código para la siguiente consulta
    const llenarLista = (selector, opciones, textoVacio) => {
        const lista = $(selector).empty().append($('<option>', { value: '', text: textoVacio }));
        opciones.forEach((o) => lista.append($('<option>', { value: o.nombre, text: o.nombre, 'data-codigo': o.codigo })));
        lista.prop('disabled', opciones.length === 0);
    };

    // la API responde { "1": "San José", ... }
    const consultar = (ruta) => fetch(UBICACION_API_URL + ruta)
        .then((respuesta) => {
            if (!respuesta.ok) throw new Error('HTTP ' + respuesta.status);
            return respuesta.json();
        })
        .then((datos) => Object.entries(datos).map(([codigo, nombre]) => ({ codigo, nombre: String(nombre).trim() })));

    const codigoSeleccionado = (selector) => $(selector).find('option:selected').data('codigo');

    // .val() no dispara "change", así que seleccionar por código no vuelve a mover el mapa
    const seleccionarPorCodigo = (selector, codigo) => {
        const opcion = $(selector).find('option').filter((_, o) => Number($(o).data('codigo')) === codigo);
        if (opcion.length === 0) return false;
        $(selector).val(opcion.val());
        return true;
    };

    const cargarLista = (ruta, selector, textoVacio, reintentar) => {
        $('#divErrorUbicacion').addClass('d-none');
        $(selector).prop('disabled', true);
        return consultar(ruta)
            .then((opciones) => llenarLista(selector, opciones, textoVacio))
            .catch((error) => {
                console.error('Error al consultar ' + ruta, error);
                llenarLista(selector, [], textoVacio);
                ultimaCarga = reintentar;
                $('#divErrorUbicacion').removeClass('d-none');
            });
    };

    this.cargarProvincias = () => {
        llenarLista('#ddCanton', [], 'Seleccione un cantón');
        llenarLista('#ddDistrito', [], 'Seleccione un distrito');
        return cargarLista('/provincias.json', '#ddProvincia', 'Seleccione una provincia', this.cargarProvincias);
    };

    this.cargarCantones = () => {
        llenarLista('#ddCanton', [], 'Seleccione un cantón');
        llenarLista('#ddDistrito', [], 'Seleccione un distrito');
        const provincia = codigoSeleccionado('#ddProvincia');
        if (!provincia) return Promise.resolve();
        return cargarLista(`/provincia/${provincia}/cantones.json`, '#ddCanton', 'Seleccione un cantón', this.cargarCantones);
    };

    this.cargarDistritos = () => {
        llenarLista('#ddDistrito', [], 'Seleccione un distrito');
        const provincia = codigoSeleccionado('#ddProvincia');
        const canton = codigoSeleccionado('#ddCanton');
        if (!provincia || !canton) return Promise.resolve();
        return cargarLista(`/provincia/${provincia}/canton/${canton}/distritos.json`, '#ddDistrito', 'Seleccione un distrito', this.cargarDistritos);
    };

    this.reintentar = () => {
        if (ultimaCarga) ultimaCarga();
    };

    // reenvío: selecciona por nombre y espera cada consulta
    this.seleccionar = async (provincia, canton, distrito) => {
        $('#ddProvincia').val(provincia);
        await this.cargarCantones();
        $('#ddCanton').val(canton);
        await this.cargarDistritos();
        $('#ddDistrito').val(distrito);
    };

    // #endregion

    // #region Nominatim (geocodificación)

    // respeta la pausa entre consultas aunque el usuario haga varios clics seguidos
    const consultarGeo = async (ruta) => {
        const ahora = Date.now();
        const turno = Math.max(ahora, siguienteConsultaGeo);
        siguienteConsultaGeo = turno + UBICACION_GEO_PAUSA_MS;
        if (turno > ahora) await new Promise((resolver) => setTimeout(resolver, turno - ahora));

        const respuesta = await fetch(UBICACION_GEO_URL + ruta + '&format=jsonv2&accept-language=es');
        if (!respuesta.ok) throw new Error('HTTP ' + respuesta.status);
        return respuesta.json();
    };

    // aviso debajo de las listas; sin mensaje lo oculta
    const avisarUbicacion = (mensaje) => {
        $('#lblAvisoUbicacion').text(mensaje || '').toggleClass('d-none', !mensaje);
    };

    // deja provincia, cantón y distrito en blanco para que el usuario los elija de nuevo
    const limpiarListas = () => {
        $('#ddProvincia').val('');
        llenarLista('#ddCanton', [], 'Seleccione un cantón');
        llenarLista('#ddDistrito', [], 'Seleccione un distrito');
    };

    // el punto no está en tierra de Costa Rica: se quitan el marcador, las coordenadas y las listas
    const rechazarPunto = (mensaje) => {
        if (marcador) {
            mapa.removeLayer(marcador);
            marcador = null;
        }
        $('#txtLatitud').val('');
        $('#txtLongitud').val('');
        limpiarListas();
        avisarUbicacion(mensaje);
    };

    // marcador a listas. Primero confirma que el punto esté en tierra de Costa Rica;
    // luego usa el código postal (PCCDD) para elegir provincia, cantón y distrito
    const buscarUbicacionDelPunto = async (lat, lng) => {
        const turno = ++turnoGeo;
        limpiarListas();          // nunca se conservan las listas del punto anterior
        avisarUbicacion('');
        try {
            const datos = await consultarGeo(`/reverse?lat=${lat}&lon=${lng}&zoom=14&addressdetails=1`);
            if (turno !== turnoGeo) return;   // hubo otra acción más reciente

            const direccion = datos.address || {};
            if (datos.error || !direccion.country_code) {
                rechazarPunto('El punto no corresponde a tierra firme. Marque la ubicación de la finca dentro de Costa Rica.');
                return;
            }
            if (direccion.country_code !== 'cr') {
                rechazarPunto('El punto está fuera de Costa Rica. Marque la ubicación de la finca dentro del país.');
                return;
            }

            const postal = String(direccion.postcode || '');
            if (!/^\d{5}$/.test(postal) || !seleccionarPorCodigo('#ddProvincia', Number(postal.slice(0, 1)))) {
                avisarUbicacion('No se pudo identificar la provincia, el cantón y el distrito de este punto. Selecciónelos en las listas.');
                return;
            }
            await this.cargarCantones();
            if (turno !== turnoGeo) return;
            if (!seleccionarPorCodigo('#ddCanton', Number(postal.slice(1, 3)))) {
                avisarUbicacion('Seleccione el cantón y el distrito en las listas.');
                return;
            }
            await this.cargarDistritos();
            if (turno !== turnoGeo) return;
            if (!seleccionarPorCodigo('#ddDistrito', Number(postal.slice(3, 5)))) {
                avisarUbicacion('Seleccione el distrito en la lista.');
            }
        } catch (error) {
            console.error('No se pudo obtener la provincia, el cantón y el distrito del punto', error);
            if (turno !== turnoGeo) return;
            avisarUbicacion('No se pudo identificar la ubicación del punto. Seleccione la provincia, el cantón y el distrito en las listas.');
        }
    };

    let busquedaEnCurso = Promise.resolve();
    const completarListasDesdePunto = (lat, lng) => {
        busquedaEnCurso = buscarUbicacionDelPunto(lat, lng);
    };

    // termina cuando ya se sabe la ubicación del último punto marcado
    this.esperarBusqueda = () => busquedaEnCurso;

    // la API de ubicaciones llama "Central" al cantón cabecera; OpenStreetMap usa el nombre de la provincia
    const nombreCanton = () => ($('#ddCanton').val() === 'Central' ? $('#ddProvincia').val() : $('#ddCanton').val());

    // listas → mapa
    const irALugar = async (partes, colocarMarcadorEnElCentro) => {
        if (partes.some((parte) => !parte)) return;
        const turno = ++turnoGeo;
        try {
            const resultados = await consultarGeo('/search?limit=1&countrycodes=cr&q=' + encodeURIComponent(partes.concat('Costa Rica').join(', ')));
            if (turno !== turnoGeo || resultados.length === 0) return;

            const lugar = resultados[0];
            const [sur, norte, oeste, este] = lugar.boundingbox.map(Number);
            mapa.fitBounds([[sur, oeste], [norte, este]]);

            if (colocarMarcadorEnElCentro) {
                this.colocarMarcador(Number(lugar.lat), Number(lugar.lon), true);
                $('#lblAvisoMarcador').removeClass('d-none');
            }
        } catch (error) {
            console.error('No se pudo ubicar ' + partes.join(', ') + ' en el mapa', error);
        }
    };

    // eventos del usuario en las listas
    this.alCambiarProvincia = () => {
        avisarUbicacion('');
        this.cargarCantones();
        irALugar([$('#ddProvincia').val()], false);
    };

    this.alCambiarCanton = () => {
        avisarUbicacion('');
        this.cargarDistritos();
        irALugar([nombreCanton(), $('#ddProvincia').val()], false);
    };

    this.alCambiarDistrito = () => {
        avisarUbicacion('');
        irALugar([$('#ddDistrito').val(), nombreCanton(), $('#ddProvincia').val()], true);
    };

    // #endregion

    // #region mapa

    // el usuario eligió el punto (clic, arrastre o coordenadas escritas)
    const puntoElegidoPorUsuario = (lat, lng) => {
        $('#lblAvisoMarcador').addClass('d-none');
        completarListasDesdePunto(lat, lng);
    };

    this.iniciarMapa = () => {
        const limitesMapa = L.latLngBounds([limites.latMin, limites.lngMin], [limites.latMax, limites.lngMax]);
        mapa = L.map('mapaFinca', { maxBounds: limitesMapa.pad(0.1), minZoom: UBICACION_ZOOM_PAIS })
            .setView(UBICACION_CENTRO, UBICACION_ZOOM_PAIS);

        L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
            maxZoom: 19,
            attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a>'
        }).addTo(mapa);

        mapa.on('click', (evento) => {
            const { lat, lng } = evento.latlng;
            if (!dentroDeLimites(lat, lng)) return;
            this.colocarMarcador(lat, lng, true);
            puntoElegidoPorUsuario(lat, lng);
        });
    };

    // actualizarCampos = true cuando el punto debe escribirse en latitud y longitud
    this.colocarMarcador = (lat, lng, actualizarCampos) => {
        if (!dentroDeLimites(lat, lng)) return;

        if (!marcador) {
            marcador = L.marker([lat, lng], { draggable: true, title: 'Ubicación de la finca' }).addTo(mapa);
            marcador.on('dragend', () => {
                const punto = marcador.getLatLng();
                if (dentroDeLimites(punto.lat, punto.lng)) {
                    this.colocarMarcador(punto.lat, punto.lng, true);
                    puntoElegidoPorUsuario(punto.lat, punto.lng);
                } else {
                    this.moverMarcadorDesdeCampos();   // fuera de Costa Rica: vuelve al último punto válido
                }
            });
        } else {
            marcador.setLatLng([lat, lng]);
        }

        if (actualizarCampos) {
            $('#txtLatitud').val(lat.toFixed(6));
            $('#txtLongitud').val(lng.toFixed(6));
        }
    };

    // coordenadas escritas a mano; completarListas = false en el reenvío para conservar sus datos
    this.moverMarcadorDesdeCampos = (completarListas = false) => {
        const lat = parseFloat($('#txtLatitud').val());
        const lng = parseFloat($('#txtLongitud').val());

        if (!dentroDeLimites(lat, lng)) {
            if (marcador) {
                mapa.removeLayer(marcador);
                marcador = null;
            }
            return;
        }
        this.colocarMarcador(lat, lng, false);
        mapa.setView([lat, lng], Math.max(mapa.getZoom(), UBICACION_ZOOM_FINCA));
        if (completarListas) puntoElegidoPorUsuario(lat, lng);
    };

    // Leaflet calcula mal el tamaño si el mapa estuvo oculto (al volver al paso 1)
    this.refrescar = () => {
        if (mapa) mapa.invalidateSize();
    };

    // #endregion

    // datos que se enviarán al API
    this.obtenerDatos = () => ({
        latitud: parseFloat($('#txtLatitud').val()),
        longitud: parseFloat($('#txtLongitud').val()),
        provincia: $('#ddProvincia').val(),
        canton: $('#ddCanton').val(),
        distrito: $('#ddDistrito').val()
    });
}