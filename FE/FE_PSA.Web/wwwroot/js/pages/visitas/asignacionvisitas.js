// asignar y reasignar visitas (administrador)
// los datos vienen de /Visitas/DatosAsignacion y las acciones van a /Visitas/Asignar y /Visitas/Reasignar;
// el servidor agrega el rol y la cuenta de la sesión antes de llamar al API

function AsignacionVisitas() {
    let pendientes = [];
    let asignadas = [];
    let evaluadas = [];
    let ingenieros = [];
    let fincaSeleccionada = null;

    this.iniciarVista = () => {
        $('#tblPendientes').on('click', '[data-accion="asignar"]', (evento) => this.abrirAsignacion(Number($(evento.currentTarget).data('id'))));
        $('#tblPendientes').on('click', '[data-accion="ver-motivo"]', (evento) => {
            evento.preventDefault();
            this.abrirMotivoRechazo(Number($(evento.currentTarget).data('id')));
        });
        $('#tblAsignadas, #tblEnEvaluacion').on('click', '[data-accion="reasignar"]', (evento) => this.abrirReasignacion(Number($(evento.currentTarget).data('id'))));
        $('#btnAsignar').on('click', () => this.asignarVisita());
        $('#btnReasignar').on('click', () => this.reasignarVisita());
        $('#btnAsignarOtroIngeniero').on('click', () => {
            bootstrap.Modal.getOrCreateInstance('#mdlMotivoRechazo').hide();
            this.abrirAsignacion(fincaSeleccionada.idPropiedad);
        });

        this.cargarVisitas();
    };

    this.cargarVisitas = async () => {
        const respuesta = await obtenerJson('/Visitas/DatosAsignacion');
        if (respuesta.result !== 'ok') {
            mostrarMensaje(respuesta.message, 'danger');
            return;
        }
        pendientes = respuesta.data.pendientes;
        asignadas = respuesta.data.asignadas;
        evaluadas = respuesta.data.evaluadas;
        ingenieros = respuesta.data.ingenieros;
        this.mostrarPendientes();
        this.mostrarAsignadas('tblAsignadas', 'Asignada');
        this.mostrarAsignadas('tblEnEvaluacion', 'EnEvaluacion');
        this.mostrarEvaluadas();
    };

    this.mostrarEvaluadas = () => {
        const cuerpo = $('#tblEvaluadas tbody').empty();
        const url = $('#tblEvaluadas').data('url-detalle');
        evaluadas.forEach((finca) => {
            const estado = ESTADOS_FINCA[finca.estado];
            cuerpo.append(`<tr>
                <td>${finca.idPropiedad}</td>
                <td>${escaparHtml(finca.nombre)}</td>
                <td>${escaparHtml(finca.ubicacion)}</td>
                <td>${escaparHtml(finca.propietario)}</td>
                <td><span class="etiqueta-estado ${estado.clase}">${estado.texto}</span></td>
                <td class="tabla-datos__acciones"><a class="btn btn-sm boton-secundario" href="${url}/${finca.idPropiedad}">Ver resultado</a></td>
            </tr>`);
        });
    };

    this.mostrarPendientes = () => {
        const cuerpo = $('#tblPendientes tbody').empty();
        pendientes.forEach((finca) => {
            const rechazo = finca.rechazoPrevio
                ? `<span class="rechazo-previo">${escaparHtml(finca.rechazoPrevio.ingeniero)} · ${escaparHtml(finca.rechazoPrevio.fecha)}</span><br />
                   <a href="#" class="enlace" data-accion="ver-motivo" data-id="${finca.idPropiedad}">Ver motivo</a>`
                : '—';
            cuerpo.append(`<tr>
                <td>${finca.idPropiedad}</td>
                <td>${escaparHtml(finca.nombre)}</td>
                <td>${escaparHtml(finca.ubicacion)}</td>
                <td>${escaparHtml(finca.hectareas)}</td>
                <td>${escaparHtml(finca.fechaRegistro)}</td>
                <td><span class="etiqueta-estado estado-pendiente-evaluacion">Pendiente de evaluación</span></td>
                <td>${rechazo}</td>
                <td class="tabla-datos__acciones">
                    <button type="button" class="btn btn-sm boton-principal" data-accion="asignar" data-id="${finca.idPropiedad}">Asignar</button>
                </td>
            </tr>`);
        });
        $('#divPendientesVacia').toggleClass('d-none', pendientes.length > 0);
    };

    this.mostrarAsignadas = (idTabla, pestana) => {
        const cuerpo = $('#' + idTabla + ' tbody').empty();
        asignadas.filter((asignacion) => asignacion.pestana === pestana).forEach((asignacion) => {
            const etiqueta = asignacion.estado === 'EnVisita'
                ? '<span class="etiqueta-estado estado-en-evaluacion">En evaluación</span>'
                : asignacion.estado === 'PendienteAceptacion'
                    ? '<span class="etiqueta-estado estado-asignada">Asignada (por aceptar)</span>'
                    : '<span class="etiqueta-estado estado-asignada">Asignada</span>';
            cuerpo.append(`<tr>
                <td>${asignacion.idPropiedad}</td>
                <td>${escaparHtml(asignacion.nombre)}</td>
                <td>${escaparHtml(asignacion.ubicacion)}</td>
                <td>${escaparHtml(asignacion.ingeniero)}</td>
                <td>${escaparHtml(asignacion.fechaAsignacion)}</td>
                <td>${asignacion.diasTranscurridos}</td>
                <td>${etiqueta}</td>
                <td class="tabla-datos__acciones">
                    <button type="button" class="btn btn-sm boton-principal" data-accion="reasignar" data-id="${asignacion.idAsignacion}">Reasignar</button>
                </td>
            </tr>`);
        });
    };

    this.abrirAsignacion = (idPropiedad) => {
        fincaSeleccionada = pendientes.find((finca) => finca.idPropiedad === idPropiedad);
        if (!fincaSeleccionada) return;
        limpiarErrores('frmAsignarVisita');
        $('#lblFincaAsignar').text(fincaSeleccionada.nombre + ' · ' + fincaSeleccionada.ubicacion);
        const opciones = $('#divIngenierosAsignar').empty();
        if (ingenieros.length === 0) {
            opciones.append('<p class="texto-ayuda mb-0">No hay ingenieros con cuenta aprobada y activa.</p>');
        }
        ingenieros.forEach((ingeniero) => {
            opciones.append(`<div class="form-check">
                <input id="rdbIngeniero${ingeniero.id}" class="form-check-input campo-opcion" type="radio" name="ingeniero" value="${ingeniero.id}" />
                <label for="rdbIngeniero${ingeniero.id}" class="form-check-label">${escaparHtml(ingeniero.nombre)} <span class="texto-ayuda">(${ingeniero.asignacionesActivas} activas)</span></label>
            </div>`);
        });
        bootstrap.Modal.getOrCreateInstance('#mdlAsignarVisita').show();
    };

    this.asignarVisita = async () => {
        limpiarErrores('frmAsignarVisita');
        const idIngeniero = Number($('input[name="ingeniero"]:checked').val() || 0);
        if (!idIngeniero) {
            mostrarErrorGrupo('divIngenierosAsignar', 'IngenieroAsignar', 'Elige un ingeniero.');
            return;
        }

        $('#btnAsignar').prop('disabled', true);
        const respuesta = await enviarPost('/Visitas/Asignar', {
            idPropiedad: fincaSeleccionada.idPropiedad,
            idCuentaIngeniero: idIngeniero
        });
        $('#btnAsignar').prop('disabled', false);

        bootstrap.Modal.getOrCreateInstance('#mdlAsignarVisita').hide();
        mostrarMensaje(respuesta.message, respuesta.result === 'ok' ? 'success' : 'danger');
        this.cargarVisitas();
    };

    this.abrirMotivoRechazo = (idPropiedad) => {
        fincaSeleccionada = pendientes.find((finca) => finca.idPropiedad === idPropiedad);
        if (!fincaSeleccionada || !fincaSeleccionada.rechazoPrevio) return;
        const rechazo = fincaSeleccionada.rechazoPrevio;
        $('#lblFincaRechazo').text(fincaSeleccionada.nombre + ' · ' + fincaSeleccionada.ubicacion);
        $('#lblIngenieroRechazo').text(rechazo.ingeniero);
        $('#lblFechaRechazo').text(rechazo.fecha + ' · ' + rechazo.hora);
        $('#lblMotivoRechazo').text(rechazo.motivo);
        bootstrap.Modal.getOrCreateInstance('#mdlMotivoRechazo').show();
    };

    this.abrirReasignacion = (idAsignacion) => {
        fincaSeleccionada = asignadas.find((asignacion) => asignacion.idAsignacion === idAsignacion);
        if (!fincaSeleccionada) return;
        limpiarErrores('frmReasignarVisita');
        $('#txtMotivoReasignacion').val('');
        $('#lblFincaReasignar').text(fincaSeleccionada.nombre + ' · ' + fincaSeleccionada.ubicacion + '. Ingeniero actual: ' + fincaSeleccionada.ingeniero + '.');
        const lista = $('#ddIngenieroDestino').empty().append($('<option>', { value: '', text: 'Elige un ingeniero' }));
        ingenieros.filter((ingeniero) => ingeniero.id !== fincaSeleccionada.idIngeniero)
            .forEach((ingeniero) => lista.append($('<option>', { value: ingeniero.id, text: ingeniero.nombre })));
        bootstrap.Modal.getOrCreateInstance('#mdlReasignarVisita').show();
    };

    this.reasignarVisita = async () => {
        limpiarErrores('frmReasignarVisita');
        const idIngeniero = Number($('#ddIngenieroDestino').val() || 0);
        const motivo = ($('#txtMotivoReasignacion').val() || '').trim();
        let valido = true;
        if (!idIngeniero) {
            mostrarErrorCampo('ddIngenieroDestino', 'Elige el ingeniero destino.');
            valido = false;
        }
        if (!motivo) {
            mostrarErrorCampo('txtMotivoReasignacion', 'Indica el motivo de la reasignación.');
            valido = false;
        }
        if (!valido) return;

        $('#btnReasignar').prop('disabled', true);
        const respuesta = await enviarPost('/Visitas/Reasignar', {
            idAsignacion: fincaSeleccionada.idAsignacion,
            idCuentaIngenieroNuevo: idIngeniero,
            motivo
        });
        $('#btnReasignar').prop('disabled', false);

        bootstrap.Modal.getOrCreateInstance('#mdlReasignarVisita').hide();
        mostrarMensaje(respuesta.message, respuesta.result === 'ok' ? 'success' : 'danger');
        this.cargarVisitas();
    };
}

document.addEventListener('DOMContentLoaded', () => {
    const vista = new AsignacionVisitas();
    vista.iniciarVista();
});
