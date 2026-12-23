// pagos (administrador): planes, activación y generación de los pagos del mes
function PagosAdmin() {
    const self = this;
    const CLASE = { Activo: 'dueno-estado-activa', Pendiente: 'estado-pendiente-evaluacion', Inactivo: 'dueno-estado-inactiva' };
    const MESES = ['enero', 'febrero', 'marzo', 'abril', 'mayo', 'junio', 'julio', 'agosto', 'setiembre', 'octubre', 'noviembre', 'diciembre'];
    let planes = [];

    function colones(n) { return n == null ? '—' : '₡' + String(Math.round(n)).replace(/\B(?=(\d{3})+(?!\d))/g, ' '); }

    // "2026-12-01T00:00:00" es un mes, no una fecha exacta
    function mes(texto) {
        if (!texto) return '—';
        const p = texto.split('-');
        return MESES[Number(p[1]) - 1] + ' ' + p[0];
    }

    this.render = function () {
        const q = $('#buscar').val().trim().toLowerCase();
        const est = $('#filtroEstado').val();
        const url = $('#cuerpoPagos').data('url-detalle');
        const filas = planes.filter(function (d) {
            return (!est || d.estadoPlan === est) && (!q || (d.finca + ' ' + d.propietario).toLowerCase().includes(q));
        });
        $('#vacioPagos').toggleClass('d-none', filas.length > 0);
        $('#cuerpoPagos').html(filas.map(function (d) {
            const activar = d.estadoPlan === 'Pendiente'
                ? '<button type="button" class="btn btn-sm boton-principal me-1" data-activar="' + d.id + '">Activar plan</button>' : '';
            const pendiente = d.pagoPendienteMes ? ' <span class="etiqueta-modificado">Pago de este mes pendiente</span>' : '';
            return '<tr><td>' + escaparHtml(d.finca) + '</td><td>' + escaparHtml(d.propietario) + '</td><td>' + colones(d.pagoMensual) + '</td><td>' +
                mes(d.ultimoPago) + '</td><td>' + mes(d.proximoPago) + pendiente + '</td><td><span class="etiqueta-estado ' + CLASE[d.estadoPlan] + '">' + escaparHtml(d.estadoPlan) + '</span></td>' +
                '<td class="text-end text-nowrap">' + activar + '<a class="btn btn-sm boton-secundario" href="' + url + '/' + d.id + '">Ver detalle</a></td></tr>';
        }).join(''));
        $('#btnGenerarMes').prop('disabled', !planes.some(function (d) { return d.pagoPendienteMes; }));
    };

    this.cargar = async function () {
        const respuesta = await obtenerJson('/PagosAdmin/Listar');
        if (respuesta.result !== 'ok') mostrarMensaje(respuesta.message, 'danger');
        planes = (respuesta.data || []).map(function (d) { return Object.assign(d, { finca: d.nombre || 'Finca ' + d.id }); });
        self.render();
    };

    async function ejecutar(boton, url, datos) {
        boton.prop('disabled', true);
        const respuesta = await enviarPost(url, datos);
        mostrarMensaje(respuesta.message, respuesta.result === 'ok' ? 'success' : 'danger');
        await self.cargar();
    }

    this.init = function () {
        $('#buscar').on('input', self.render);
        $('#filtroEstado').on('change', self.render);
        $('#btnGenerarMes').on('click', function () { ejecutar($(this), '/PagosAdmin/GenerarMes', {}); });
        $('#cuerpoPagos').on('click', '[data-activar]', function () {
            const plan = planes.find((d) => d.id === Number($(this).data('activar')));
            ejecutar($(this), '/PagosAdmin/Activar', { idPropiedad: plan.id, idVersionTecnica: plan.idVersionTecnica });
        });
        self.cargar();
    };
}
$(function () { new PagosAdmin().init(); });
