// catálogos: solo Uso de suelo se puede agregar y editar; los demás los usa el cálculo del pago
function Catalogos() {
    const self = this;
    const TITULOS = { Superficie: 'Tipo de superficie', Vegetacion: 'Tipo de vegetación', UsoSuelo: 'Uso de suelo' };
    let items = [];
    let actual = 'Superficie';
    let idEdicion = 0;
    let itemPendiente = null;

    const modal = (id) => bootstrap.Modal.getOrCreateInstance(document.getElementById(id));
    const buscar = (id) => items.find((x) => x.id === Number(id));

    this.render = function () {
        const editable = actual === 'UsoSuelo';
        const filas = items.filter((x) => x.catalogo === actual);
        $('#tituloCatalogo').text(TITULOS[actual]);
        $('#btnAgregar').toggleClass('d-none', !editable);
        $('#avisoSistema').toggleClass('d-none', editable);
        $('#vacioCatalogo').toggleClass('d-none', filas.length > 0);
        $('#cuerpoCatalogo').html(filas.map(function (f) {
            const estado = f.activo
                ? '<span class="etiqueta-estado dueno-estado-activa">Activo</span>'
                : '<span class="etiqueta-estado dueno-estado-inactiva">Inactivo</span>';
            const editar = f.esSistema ? '' : '<button type="button" class="btn btn-sm boton-secundario me-1" data-editar="' + f.id + '">Editar</button>';
            return '<tr><td>' + escaparHtml(f.codigo) + '</td><td>' + escaparHtml(f.descripcion) + '</td><td>' + estado + '</td><td class="text-end">' + editar +
                '<button type="button" class="btn btn-sm boton-secundario" data-toggle="' + f.id + '">' + (f.activo ? 'Desactivar' : 'Activar') + '</button></td></tr>';
        }).join(''));
    };

    this.cargar = async function () {
        const respuesta = await obtenerJson('/Configuracion/ListarCatalogos');
        if (respuesta.result !== 'ok') mostrarMensaje(respuesta.message, 'danger');
        items = respuesta.data || [];
        self.render();
    };

    function limpiarErroresItem() {
        $('#errCodigo, #errDescripcion, #errGuardar').addClass('d-none');
        $('#itemCodigo, #itemDescripcion').removeClass('is-invalid').removeAttr('aria-invalid');
    }

    function marcarVacio(campo, error) {
        const vacio = !$(campo).val().trim();
        $(error).toggleClass('d-none', !vacio);
        $(campo).toggleClass('is-invalid', vacio).attr('aria-invalid', String(vacio));
        return vacio;
    }

    function abrirItem(item) {
        idEdicion = item ? item.id : 0;
        limpiarErroresItem();
        $('#mdlItemTitulo').text(item ? 'Editar ítem' : 'Agregar ítem');
        $('#itemCodigo').val(item ? item.codigo : '');
        $('#itemDescripcion').val(item ? item.descripcion : '');
        modal('mdlItem').show();
    }

    async function guardarItem() {
        limpiarErroresItem();
        const faltaCodigo = marcarVacio('#itemCodigo', '#errCodigo');
        const faltaDescripcion = marcarVacio('#itemDescripcion', '#errDescripcion');
        if (faltaCodigo || faltaDescripcion) return;

        const boton = $('#btnGuardarItem').prop('disabled', true);
        const respuesta = await enviarPost('/Configuracion/GuardarItem', {
            id: idEdicion, catalogo: actual, codigo: $('#itemCodigo').val().trim(), descripcion: $('#itemDescripcion').val().trim()
        });
        boton.prop('disabled', false);
        if (respuesta.result !== 'ok') {
            $('#errGuardar').text(respuesta.message).removeClass('d-none');
            return;
        }
        modal('mdlItem').hide();
        mostrarMensaje(respuesta.message, 'success');
        await self.cargar();
    }

    function pedirCambio(item) {
        itemPendiente = item;
        $('#textoConfirmar').text('¿Seguro que deseas ' + (item.activo ? 'desactivar' : 'activar') + ' "' + item.descripcion + '"?');
        modal('mdlConfirmar').show();
    }

    async function confirmarCambio() {
        modal('mdlConfirmar').hide();
        const respuesta = await enviarPost('/Configuracion/CambiarEstadoItem', { id: itemPendiente.id, activo: !itemPendiente.activo });
        mostrarMensaje(respuesta.message, respuesta.result === 'ok' ? 'success' : 'danger');
        await self.cargar();
    }

    this.init = function () {
        $('#tabsCatalogo').on('click', 'button[data-cat]', function () {
            actual = $(this).data('cat');
            $('#tabsCatalogo .nav-link').removeClass('active');
            $(this).addClass('active');
            ocultarMensaje();
            self.render();
        });
        $('#btnAgregar').on('click', () => abrirItem(null));
        $('#btnGuardarItem').on('click', guardarItem);
        $('#cuerpoCatalogo').on('click', '[data-editar]', function () { abrirItem(buscar($(this).data('editar'))); });
        $('#cuerpoCatalogo').on('click', '[data-toggle]', function () { pedirCambio(buscar($(this).data('toggle'))); });
        $('#btnConfirmar').on('click', confirmarCambio);
        self.cargar();
    };
}
$(function () { new Catalogos().init(); });
