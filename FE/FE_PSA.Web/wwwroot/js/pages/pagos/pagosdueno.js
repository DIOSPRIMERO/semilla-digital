function PagosDueno() {
    const self = this;
    const CLASE = { Activo: 'dueno-estado-activa', 'Sin plan': 'estado-pendiente-evaluacion' };
    const MESES = ['enero', 'febrero', 'marzo', 'abril', 'mayo', 'junio', 'julio', 'agosto', 'setiembre', 'octubre', 'noviembre', 'diciembre'];

    function colones(n) { return n > 0 ? '₡' + String(Math.round(n)).replace(/\B(?=(\d{3})+(?!\d))/g, ' ') : '—'; }
    function menos(n) { return n > 0 ? '-' + colones(n) : '—'; }
    function mesTexto(m) { const p = m.split('-'); return MESES[Number(p[1]) - 1] + ' ' + p[0]; }
    function mesDe(h) { return String(h.periodo).substring(0, 7); }
    function siguienteMes(m) {
        const p = m.split('-');
        let anio = Number(p[0]);
        let mes = Number(p[1]) + 1;
        if (mes > 12) { mes = 1; anio++; }
        return anio + '-' + String(mes).padStart(2, '0');
    }
    // el calculo del API llega en PascalCase; se acepta también camelCase
    function campo(obj, nombre) {
        if (!obj) return null;
        if (obj[nombre] !== undefined) return obj[nombre];
        const alterno = nombre.charAt(0).toLowerCase() + nombre.slice(1);
        return obj[alterno] !== undefined ? obj[alterno] : null;
    }
    function numero(v) { const n = Number(v); return Number.isFinite(n) ? n : 0; }

    // proyección: desglose aprobado; pago registrado: columnas del pago
    function montos(h) {
        const c = h.calculo || {};
        if (h.tipo === 'PagoRegistrado') {
            return {
                bruto: numero(campo(c, 'MontoBruto')), plataforma: numero(campo(c, 'DeduccionPlataformaMonto')),
                ingeniero: numero(campo(c, 'DeduccionIngenieroMonto')), neto: numero(campo(c, 'MontoNeto'))
            };
        }
        const d = campo(c, 'Deducciones') || {};
        return {
            bruto: numero(campo(d, 'MontoBruto')), plataforma: numero(campo(d, 'MontoPlataforma')),
            ingeniero: numero(campo(d, 'MontoIngeniero')), neto: numero(campo(d, 'MontoNeto'))
        };
    }

    function mostrarError(texto) { $('#divMensajePagos').text(texto).removeClass('d-none'); }
    function ocultarError() { $('#divMensajePagos').addClass('d-none').text(''); }

    function resumen(estado, pago, proximo) {
        $('#resumenPago').html(
            '<div class="col-md-4"><div class="tarjeta p-3 h-100"><div class="text-secondary small">Estado del plan</div><span class="etiqueta-estado ' + CLASE[estado] + '">' + escaparHtml(estado) + '</span></div></div>' +
            '<div class="col-md-4"><div class="tarjeta p-3 h-100"><div class="text-secondary small">Pago mensual (neto)</div><div class="fs-4 fw-bold">' + colones(pago) + '</div></div></div>' +
            '<div class="col-md-4"><div class="tarjeta p-3 h-100"><div class="text-secondary small">Próximo pago</div><div class="fs-4 fw-bold">' + escaparHtml(proximo) + '</div></div></div>');
    }

    this.render = async function (id) {
        ocultarError();
        $('#cuerpoHistorial').empty();
        if (!id) {
            resumen('Sin plan', 0, '—');
            $('#vacioHistorial').removeClass('d-none');
            return;
        }
        const respuesta = await obtenerJson('/PagosDueno/Historial?id=' + encodeURIComponent(id));
        if (respuesta.result !== 'ok') {
            mostrarError(respuesta.message || 'No se pudo cargar el historial de pagos.');
            resumen('Sin plan', 0, '—');
            $('#vacioHistorial').removeClass('d-none');
            return;
        }
        const filas = respuesta.data || [];
        $('#vacioHistorial').toggleClass('d-none', filas.length > 0);
        if (filas.length === 0) {
            resumen('Sin plan', 0, '—');
            return;
        }
        // el API entrega primero el período más reciente
        const ultima = filas[0];
        const proximo = ultima.tipo === 'Proyeccion' ? mesDe(ultima) : siguienteMes(mesDe(ultima));
        resumen('Activo', montos(ultima).neto, mesTexto(proximo));

        const urlRep = $('#cuerpoHistorial').data('url-reporte');
        $('#cuerpoHistorial').html(filas.map(function (h) {
            const m = montos(h);
            const mes = mesDe(h);
            const etiqueta = h.tipo === 'Proyeccion' ? ' <span class="text-secondary small">(proyección)</span>' : '';
            return '<tr><td>' + mesTexto(mes) + etiqueta + '</td><td>' + colones(m.bruto) + '</td><td>' + menos(m.plataforma) + '</td><td>' + menos(m.ingeniero) + '</td><td><strong>' + colones(m.neto) + '</strong></td>' +
                '<td class="text-end"><a class="btn btn-sm boton-secundario" href="' + urlRep + '?id=' + encodeURIComponent(id) + '&mes=' + mes + '">Ver cálculo</a></td></tr>';
        }).join(''));
    };

    this.init = async function () {
        const respuesta = await obtenerJson('/Fincas/ListarMisFincas');
        if (respuesta.result !== 'ok') {
            mostrarError(respuesta.message || 'No se pudieron cargar sus fincas.');
            resumen('Sin plan', 0, '—');
            $('#vacioHistorial').removeClass('d-none');
            return;
        }
        const fincas = respuesta.data || [];
        if (fincas.length === 0) {
            $('#selFinca').empty();
            await self.render(null);
            return;
        }
        $('#selFinca').html(fincas.map(function (f) {
            const nombre = f.nombre && String(f.nombre).trim() ? f.nombre : 'Finca ' + f.idPropiedad;
            return '<option value="' + f.idPropiedad + '">' + escaparHtml(nombre) + ' (' + f.idPropiedad + ')</option>';
        }).join('')).on('change', function () { self.render($(this).val()); });
        // abre la finca indicada en ?finca=; si no viene, la primera que tenga plan
        const pedida = new URLSearchParams(window.location.search).get('finca');
        const inicial = fincas.find(function (f) { return String(f.idPropiedad) === pedida; })
            || fincas.find(function (f) { return f.estado === 'Activa'; }) || fincas[0];
        $('#selFinca').val(inicial.idPropiedad);
        await self.render(inicial.idPropiedad);
    };
}
$(function () { new PagosDueno().init(); });
