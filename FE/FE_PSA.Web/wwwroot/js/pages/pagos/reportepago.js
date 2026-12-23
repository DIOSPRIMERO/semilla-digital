function ReportePago() {
    const MESES = ['enero', 'febrero', 'marzo', 'abril', 'mayo', 'junio', 'julio', 'agosto', 'setiembre', 'octubre', 'noviembre', 'diciembre'];
    const NOMBRES = { Vegetacion: 'Vegetación', RiosQuebradas: 'Ríos y quebradas', Nacientes: 'Nacientes', Pendiente: 'Pendiente' };

    function colones(n) { return '₡' + String(Math.round(Math.abs(n))).replace(/\B(?=(\d{3})+(?!\d))/g, ' '); }
    function pct(n) { return String(Number(n)).replace('.', ','); }
    function fila(texto, valor, clase) {
        return '<tr class="' + (clase || '') + '"><td>' + texto + '</td><td class="text-end">' + valor + '</td></tr>';
    }
    function campo(obj, nombre) {
        if (!obj) return null;
        if (obj[nombre] !== undefined) return obj[nombre];
        const alterno = nombre.charAt(0).toLowerCase() + nombre.slice(1);
        return obj[alterno] !== undefined ? obj[alterno] : null;
    }
    function numero(v) { const n = Number(v); return Number.isFinite(n) ? n : 0; }
    function mesDe(h) { return String(h.periodo).substring(0, 7); }
    function mesTexto(m) { const p = m.split('-'); return MESES[Number(p[1]) - 1] + ' ' + p[0]; }
    function mostrarError(texto) { $('#divMensajePagos').text(texto).removeClass('d-none'); }

    // proyección: JSON del cálculo aprobado
    function desdeProyeccion(c) {
        const b = campo(c, 'Bonificaciones') || {};
        const d = campo(c, 'Deducciones') || {};
        const bonos = ['Vegetacion', 'RiosQuebradas', 'Nacientes', 'Pendiente'].map(function (k) {
            const x = campo(b, k) || {};
            return { texto: NOMBRES[k], cantidad: numero(campo(x, 'Cantidad')), pct: numero(campo(x, 'Porcentaje')), monto: numero(campo(x, 'Monto')) };
        });
        return {
            hectareas: numero(campo(c, 'HectareasAplicadas')), tarifa: numero(campo(c, 'TarifaAplicada')), base: numero(campo(c, 'PagoBase')),
            bonos: bonos, pctCalculado: numero(campo(b, 'PorcentajeCalculado')), tope: numero(campo(b, 'TopePct')),
            sinTope: numero(campo(b, 'MontoSinTope')), reduccion: numero(campo(b, 'MontoReduccionPorTope')),
            reconocido: numero(campo(b, 'MontoReconocido')), ajusteBon: numero(campo(b, 'AjusteRedondeo')),
            bruto: numero(campo(d, 'MontoBruto')), platPct: numero(campo(d, 'PlataformaPct')), platMonto: numero(campo(d, 'MontoPlataforma')),
            ingPct: numero(campo(d, 'IngenieroPct')), ingMonto: numero(campo(d, 'MontoIngeniero')),
            ajusteIng: numero(campo(d, 'AjusteRedondeoIngeniero')), neto: numero(campo(d, 'MontoNeto'))
        };
    }

    // pago registrado: columnas del pago y filas de detalle
    function desdePago(c) {
        const detalle = campo(c, 'Detalle') || [];
        const bonos = detalle.filter(function (x) { return campo(x, 'TipoDetalle') === 'Bonificacion'; }).map(function (x) {
            const criterio = String(campo(x, 'Criterio'));
            return { texto: NOMBRES[criterio] || criterio, cantidad: numero(campo(x, 'Cantidad')), pct: numero(campo(x, 'PorcentajeCalculado')), monto: numero(campo(x, 'MontoAplicado')) };
        });
        return {
            hectareas: numero(campo(c, 'HectareasAplicadas')), tarifa: numero(campo(c, 'TarifaAplicada')), base: numero(campo(c, 'PagoBase')),
            bonos: bonos, pctCalculado: numero(campo(c, 'PorcentajeBonificacionCalculado')), tope: numero(campo(c, 'TopeBonificacionPctAplicado')),
            sinTope: numero(campo(c, 'MontoBonificacionSinTope')), reduccion: numero(campo(c, 'MontoReduccionPorTope')),
            reconocido: numero(campo(c, 'MontoBonificaciones')), ajusteBon: numero(campo(c, 'AjusteRedondeoBonificaciones')),
            bruto: numero(campo(c, 'MontoBruto')), platPct: numero(campo(c, 'DeduccionPlataformaPctAplicada')), platMonto: numero(campo(c, 'DeduccionPlataformaMonto')),
            ingPct: numero(campo(c, 'DeduccionIngenieroPctAplicada')), ingMonto: numero(campo(c, 'DeduccionIngenieroMonto')),
            ajusteIng: numero(campo(c, 'AjusteRedondeoIngeniero')), neto: numero(campo(c, 'MontoNeto'))
        };
    }

    function modelo(h) {
        const c = h.calculo || {};
        return h.tipo === 'PagoRegistrado' ? desdePago(c) : desdeProyeccion(c);
    }

    function pintarDesglose(d) {
        let html =
            fila('Hectáreas aprobadas', String(d.hectareas).replace('.', ',') + ' ha') +
            fila('Tarifa por hectárea', colones(d.tarifa)) +
            fila('<strong>Pago base</strong>', '<strong>' + colones(d.base) + '</strong>');
        d.bonos.forEach(function (b) {
            html += fila(escaparHtml(b.texto) + (b.cantidad > 1 ? ' ×' + b.cantidad : '') + ' (+' + pct(b.pct) + '%)', '+' + colones(b.monto));
        });
        html += fila('Suma de bonificaciones (+' + pct(d.pctCalculado) + '%)', '+' + colones(d.sinTope));
        if (d.reduccion > 0) {
            html += fila('Reducción por tope (' + pct(d.tope) + '%)', '-' + colones(d.reduccion));
        }
        html += fila('Bonificaciones reconocidas', '+' + colones(d.reconocido));
        if (d.ajusteBon !== 0) {
            html += fila('Ajuste de redondeo de bonificaciones', (d.ajusteBon > 0 ? '+' : '-') + colones(d.ajusteBon));
        }
        html += fila('<strong>Pago bruto</strong>', '<strong>' + colones(d.bruto) + '</strong>') +
            fila('Deducción plataforma (' + pct(d.platPct) + '%)', '-' + colones(d.platMonto)) +
            fila('Deducción ingeniero (' + pct(d.ingPct) + '%)', '-' + colones(d.ingMonto));
        if (d.ajusteIng !== 0) {
            html += fila('Ajuste de redondeo del ingeniero', (d.ajusteIng > 0 ? '+' : '-') + colones(d.ajusteIng));
        }
        html += fila('<strong>Pago neto</strong>', '<strong>' + colones(d.neto) + '</strong>', 'table-active');
        $('#cuerpoDesglose').html(html);

        if (d.reduccion > 0) {
            $('#avisoTope').removeClass('d-none').text('⚠ Las bonificaciones (' + pct(d.pctCalculado) + '%) superan el tope de ' + pct(d.tope) + '%. Se aplicó el tope.');
        }
    }

    function pintarTransacciones(filas) {
        $('#cuerpoTransacciones').html(filas.map(function (h) {
            const registrado = h.tipo === 'PagoRegistrado';
            const estado = registrado ? 'Simulado' : 'Proyectado';
            const clase = registrado ? 'dueno-estado-activa' : 'estado-pendiente-evaluacion';
            const concepto = registrado ? 'Pago mensual' : 'Proyección del primer pago';
            return '<tr><td>' + escaparHtml(String(h.periodo).substring(0, 10).split('-').reverse().join('/')) + '</td><td>' + concepto + '</td><td class="text-end">' + colones(modelo(h).neto) +
                '</td><td><span class="etiqueta-estado ' + clase + '">' + estado + '</span></td></tr>';
        }).join(''));
    }

    this.init = async function () {
        const params = new URLSearchParams(window.location.search);
        const id = params.get('id');
        const mes = params.get('mes');
        if (!id) {
            mostrarError('Elija una finca desde Mis pagos para ver su reporte.');
            return;
        }
        const resultados = await Promise.all([
            obtenerJson('/PagosDueno/Historial?id=' + encodeURIComponent(id)),
            obtenerJson('/Fincas/ListarMisFincas')
        ]);
        const historial = resultados[0];
        const fincas = resultados[1];
        if (historial.result !== 'ok') {
            mostrarError(historial.message || 'No se pudo cargar el reporte de pago.');
            return;
        }
        const filas = historial.data || [];
        const finca = (fincas.data || []).find(function (f) { return String(f.idPropiedad) === String(id); });
        const nombre = finca && finca.nombre && String(finca.nombre).trim() ? finca.nombre : 'Finca ' + id;

        const elegida = (mes ? filas.find(function (h) { return mesDe(h) === mes; }) : null) || filas[0];
        if (!elegida) {
            $('#subtituloReporte').text(nombre);
            mostrarError('Esta finca todavía no tiene pagos ni proyección.');
            return;
        }
        $('#subtituloReporte').text(nombre + ' · ' + mesTexto(mesDe(elegida)));
        pintarDesglose(modelo(elegida));
        pintarTransacciones(filas);
    };
}
$(function () { new ReportePago().init(); });
