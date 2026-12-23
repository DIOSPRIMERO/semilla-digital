// fincas (administrador): las trae de /FincasAdmin/Listar y las filtra en el navegador
function FincasAdmin() {
    const self = this;
    const POR_PAGINA = 10;
    let fincas = [];
    let pagina = 1;

    function opciones(lista, textoTodos) {
        return '<option value="">' + textoTodos + '</option>' + lista.map(function (x) {
            return '<option value="' + escaparHtml(x) + '">' + escaparHtml(x) + '</option>';
        }).join('');
    }

    // valores distintos de una columna, en orden alfabético
    function distintos(filas, campo) {
        return Array.from(new Set(filas.map(function (f) { return f[campo]; }))).sort(function (a, b) { return a.localeCompare(b, 'es'); });
    }

    function porUbicacion() {
        const p = $('#fProvincia').val(), c = $('#fCanton').val(), d = $('#fDistrito').val();
        return fincas.filter(function (f) {
            return (!p || f.provincia === p) && (!c || f.canton === c) && (!d || f.distrito === d);
        });
    }

    function filtradas() {
        const e = $('#fEstado').val();
        return porUbicacion().filter(function (f) { return !e || f.estado === e; });
    }

    this.render = function () {
        const lista = filtradas();
        const total = lista.length;
        const paginas = Math.max(1, Math.ceil(total / POR_PAGINA));
        if (pagina > paginas) pagina = paginas;
        const ini = (pagina - 1) * POR_PAGINA;
        const url = $('#cuerpoFincas').data('url-detalle');
        $('#vacioFincas').toggleClass('d-none', total > 0);
        $('#cuerpoFincas').html(lista.slice(ini, ini + POR_PAGINA).map(function (f) {
            const estado = ESTADOS_FINCA[f.estado] || { texto: f.estado, clase: '' };
            const nombre = f.nombre || 'Finca ' + f.id;
            return '<tr><td>' + f.id + '</td><td><a href="' + url + '/' + f.id + '">' + escaparHtml(nombre) + '</a></td><td>' +
                escaparHtml(f.propietario) + '</td><td>' + escaparHtml(f.provincia + ', ' + f.canton + ', ' + f.distrito) + '</td><td><span class="etiqueta-estado ' + estado.clase + '">' +
                escaparHtml(estado.texto) + '</span></td><td class="text-end"><a class="btn btn-sm boton-secundario" href="' + url + '/' + f.id + '">Ver detalle</a></td></tr>';
        }).join(''));
        $('#conteoFincas').text(total === 0 ? 'Mostrando 0 de 0' : 'Mostrando ' + (ini + 1) + '–' + Math.min(ini + POR_PAGINA, total) + ' de ' + total);
        $('#btnAnterior').prop('disabled', pagina <= 1);
        $('#btnSiguiente').prop('disabled', pagina >= paginas);
    };

    function reiniciar() { pagina = 1; self.render(); }

    this.init = async function () {
        $('#fEstado').html('<option value="">Todos</option>' + Object.keys(ESTADOS_FINCA).map(function (clave) {
            return '<option value="' + clave + '">' + ESTADOS_FINCA[clave].texto + '</option>';
        }).join(''));
        $('#fCanton, #fDistrito').html(opciones([], 'Todos')).prop('disabled', true);

        $('#fProvincia').on('change', function () {
            const elegida = $(this).val();
            $('#fCanton, #fDistrito').val('');
            $('#fCanton').html(opciones(elegida ? distintos(porUbicacion(), 'canton') : [], 'Todos')).prop('disabled', !elegida);
            $('#fDistrito').html(opciones([], 'Todos')).prop('disabled', true);
            reiniciar();
        });
        $('#fCanton').on('change', function () {
            const elegido = $(this).val();
            $('#fDistrito').val('');
            $('#fDistrito').html(opciones(elegido ? distintos(porUbicacion(), 'distrito') : [], 'Todos')).prop('disabled', !elegido);
            reiniciar();
        });
        $('#fEstado, #fDistrito').on('change', reiniciar);
        $('#btnLimpiar').on('click', function () {
            $('#fEstado').val('');
            $('#fProvincia').val('').trigger('change');
        });
        $('#btnAnterior').on('click', function () { pagina--; self.render(); });
        $('#btnSiguiente').on('click', function () { pagina++; self.render(); });

        const respuesta = await obtenerJson('/FincasAdmin/Listar');
        if (respuesta.result !== 'ok') mostrarMensaje(respuesta.message, 'danger');
        fincas = respuesta.data || [];
        $('#fProvincia').html(opciones(distintos(fincas, 'provincia'), 'Todas'));
        self.render();
    };
}
$(function () { new FincasAdmin().init(); });
