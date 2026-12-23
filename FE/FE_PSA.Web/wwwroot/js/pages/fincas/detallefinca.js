// detalle de finca con su evaluación técnica (dueño): /Fincas/DetalleDueno?id=<número>
// junta la finca, su último envío y el resultado de la evaluación (nulo si todavía no hay)

// texto del API (BosquePrimario, Inclinada) -> texto para mostrar
const TEXTOS_CON_TILDE = { Conservacion: 'Conservación', Ganaderia: 'Ganadería' };

function humanizar(texto) {
    if (!texto) return '—';
    if (TEXTOS_CON_TILDE[texto]) return TEXTOS_CON_TILDE[texto];
    const separado = texto.replace(/([a-z])([A-Z])/g, '$1 $2');
    return separado.charAt(0).toUpperCase() + separado.slice(1).toLowerCase();
}

function construirFinca(registro, d, e) {
    const hectareas = (valor) => String(Number(valor));
    const rios = (hay) => (hay ? 'Sí' : 'No');
    const nacientes = (cantidad) => (cantidad > 0 ? `Sí (${cantidad})` : 'No');
    const vegetacion = (tipo, otra) => otra || humanizar(tipo);

    const pasos = [['Registrada', fechaCostaRica(registro.fechaRegistro)]];
    if (d.numeroEnvio > 1) pasos.push([`Reenviada (envío ${d.numeroEnvio})`, fechaCostaRica(d.fechaEnvio)]);
    // después de un reenvío la evaluación anterior ya no aplica
    if (e && registro.estado !== 'Rechazada' && new Date(e.fechaEvaluacion) < new Date(d.fechaEnvio)) e = null;

    const declarado = {
        'Hectáreas': hectareas(d.hectareas),
        'Tipo de superficie': humanizar(d.pendienteDeclarada),
        'Ríos o quebradas': rios(d.tieneRiosQuebradas),
        'Nacientes': nacientes(d.cantidadNacientes),
        'Tipo de vegetación': vegetacion(d.tipoVegetacion, d.vegetacionOtra),
        'Uso de suelo': humanizar(d.usoSuelo)
    };
    let evaluacion = null;

    if (e) {
        pasos.push([e.resultado, fechaCostaRica(e.fechaEvaluacion)]);
        evaluacion = {
            resultado: e.resultado,
            fecha: fechaCostaRica(e.fechaEvaluacion),
            ingeniero: e.ingeniero,
            motivo: e.motivoRechazo || '',
            observaciones: e.observaciones || 'Sin observaciones.',
            evidencias: (e.evidencias || []).map((f, i) => ({ numero: i + 1, url: f.urlSegura, textoAlternativo: f.observacion || 'Evidencia ' + (i + 1) })),
            tecnico: {
                'Hectáreas': hectareas(e.hectareasValidadas ?? d.hectareas),
                'Tipo de superficie': humanizar(e.pendienteValidada),
                'Ríos o quebradas': rios(e.tieneRiosQuebradasValidado),
                'Nacientes': nacientes(e.cantidadNacientesValidada),
                'Tipo de vegetación': vegetacion(e.tipoVegetacionValidada, e.vegetacionOtraValidada),
                'Uso de suelo': humanizar(e.usoSueloValidado)
            }
        };
    }

    // el paso actual, si no es uno de los que ya se agregaron
    const estado = ESTADOS_FINCA[registro.estado] || { texto: registro.estado, clase: '' };
    if (!pasos.some(([texto]) => texto === estado.texto)) pasos.push([estado.texto, 'Estado actual']);

    return {
        nombre: registro.nombre || `Finca ${registro.idPropiedad}`,
        estado,
        ubicacion: `Provincia: ${d.provincia} · Cantón: ${d.canton} · Distrito: ${d.distrito}`,
        latitud: d.latitud,
        longitud: d.longitud,
        comentario: d.comentarioDueno || 'Sin comentarios.',
        fotos: (d.fotos || []).map((f, i) => ({ numero: i + 1, url: f.urlSegura })),
        pasos,
        declarado,
        evaluacion
    };
}

function DetalleFinca() {
    const filaDato = (etiqueta, valor, extra) =>
        `<div class="dato-fila"><span class="dato-fila__etiqueta">${escaparHtml(etiqueta)}</span><span class="dato-fila__valor">${escaparHtml(valor)}${extra || ''}</span></div>`;

    this.iniciarVista = () => this.cargarFinca(new URLSearchParams(window.location.search).get('id') || '');

    this.mostrarError = (mensaje) => {
        $('#divErrorDetalle').text(mensaje || 'No fue posible consultar la finca.').removeClass('d-none');
    };

    this.cargarFinca = async (id) => {
        if (!/^[0-9]+$/.test(id)) {
            $('#divFincaNoEncontrada').removeClass('d-none');
            return;
        }
        const [lista, declaraciones, resultado] = await Promise.all([
            obtenerJson('/Fincas/ListarMisFincas'),
            obtenerJson('/Fincas/ObtenerDeclaraciones?id=' + encodeURIComponent(id)),
            obtenerJson('/Fincas/ObtenerEvaluacion?id=' + encodeURIComponent(id))
        ]);
        if (lista.result !== 'ok') { this.mostrarError(lista.message); return; }

        const registro = (lista.data || []).find((f) => String(f.idPropiedad) === id);
        if (!registro) {
            $('#divFincaNoEncontrada').removeClass('d-none');
            return;
        }
        const error = [declaraciones, resultado].find((r) => r.result !== 'ok');
        if (error) { this.mostrarError(error.message); return; }

        this.mostrarFinca(construirFinca(registro, declaraciones.data[0], resultado.data), id);
    };

    this.mostrarFinca = (finca, id) => {
        $('#lblNombreFinca').text(finca.nombre);
        $('#lblEstadoFinca').text(finca.estado.texto).addClass(finca.estado.clase);

        // solo una finca rechazada se puede corregir y reenviar
        $('#btnCorregirFinca')
            .attr('href', $('#btnCorregirFinca').data('url') + '?reenvio=' + encodeURIComponent(id))
            .toggleClass('d-none', finca.estado.texto !== 'Rechazada');
        $('#btnVerPagos')
            .attr('href', $('#btnVerPagos').data('url') + '?finca=' + encodeURIComponent(id))
            .toggleClass('d-none', finca.estado.texto !== 'Activa');
        $('#lblUbicacion').text(finca.ubicacion);
        $('#lblComentario').text(finca.comentario);

        // línea de tiempo: solo los pasos ya alcanzados
        $('#divLineaTiempo').html(finca.pasos.map(([etiqueta, fecha]) => {
            const rechazado = etiqueta === 'Rechazada' ? ' linea-tiempo__punto--rechazada' : '';
            return `<div class="linea-tiempo__paso"><div class="linea-tiempo__punto${rechazado}">${rechazado ? '✕' : '✓'}</div><strong>${escaparHtml(etiqueta)}</strong><div class="linea-tiempo__fecha">${escaparHtml(fecha)}</div></div>`;
        }).join(''));

        $('#divDeclarado').html(Object.keys(finca.declarado).map((clave) => filaDato(clave, finca.declarado[clave])).join(''));

        new GaleriaFotos('#galeriaFotos').establecer(finca.fotos);

        this.mostrarEvaluacion(finca);
        $('#divDetalleFinca').removeClass('d-none');
        // Leaflet necesita que el contenedor ya se vea para medirlo
        mostrarMapaFinca(document.getElementById('mapaDetalle'), finca.latitud, finca.longitud);
    };

    this.mostrarEvaluacion = (finca) => {
        const evaluacion = finca.evaluacion;
        // sin evaluación, se indica que está pendiente
        $('#divEvaluacionPendiente').toggleClass('d-none', evaluacion !== null);
        $('#divEvaluacion').toggleClass('d-none', evaluacion === null);
        if (evaluacion === null) return;

        $('#lblIngeniero').text('Ingeniero: ' + evaluacion.ingeniero).removeClass('d-none');
        $('#lblResultado')
            .text(evaluacion.resultado)
            .addClass(evaluacion.resultado === 'Aprobada' ? 'dueno-estado-aprobada' : 'dueno-estado-rechazada');
        $('#lblFechaEvaluacion').text(evaluacion.fecha);

        // motivo del rechazo
        $('#divMotivoRechazo')
            .text('Motivo del rechazo: ' + evaluacion.motivo)
            .toggleClass('d-none', evaluacion.resultado !== 'Rechazada');

        // datos del ingeniero; "Modificado" si difiere de lo declarado
        $('#divTecnico').html(Object.keys(evaluacion.tecnico).map((clave) => {
            const modificado = evaluacion.tecnico[clave] !== finca.declarado[clave];
            return filaDato(clave, evaluacion.tecnico[clave], modificado ? '<span class="etiqueta-modificado">Modificado</span>' : '');
        }).join(''));

        $('#lblObservaciones').text(evaluacion.observaciones);
        new GaleriaFotos('#galeriaEvidencias').establecer(evaluacion.evidencias);
    };
}

document.addEventListener('DOMContentLoaded', () => {
    const vista = new DetalleFinca();
    vista.iniciarVista();
});
