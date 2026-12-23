// formulario de evaluación técnica y paso de resolución
// el formulario y las fotos se guardan en /Visitas/GuardarEvaluacion y la decisión en /Visitas/Resolver
(() => {
    'use strict';
    const root = document.querySelector('.evaluacion-flujo');
    if (!root) return;
    const fixture = JSON.parse(document.getElementById('evaluacion-datos').textContent);
    const campos = fixture.campos.map(campo => Object.freeze(campo));
    const controles = new Map(campos.map(campo => [campo.clave, document.getElementById(`tecnico-${campo.clave}`)]));
    const valores = Object.fromEntries(campos.map(campo => [campo.clave, campo.tecnico || '']));
    const idAsignacion = Number(root.dataset.idAsignacion || 0);
    let guardando = false;
    let evidencias = [];
    // una foto guardada ya no se puede quitar: queda como evidencia de la visita
    const fotosGuardadas = new Set(fixture.evidencias.map(f => f.publicIdCloudinary));
    let fotosListas = false;   // el componente avisa una vez al crearse, todavía sin las fotos guardadas
    const cargaFotos = new CargaFotos('#cargaFotos', {
        nombreFinca: () => fixture.nombre.replace(/^Finca\s+/, ''),
        alCambiar: fotos => { if (fotosListas) actualizarEvidencias(fotos); }
    });
    const observaciones = document.getElementById('evaluacion-observaciones');
    const notification = document.getElementById('cola-notificacion');
    const guardado = document.getElementById('evaluacion-guardado');
    const modal = document.getElementById('confirmar-decision-modal');
    const motivo = document.getElementById('resolucion-motivo');
    const motivoError = document.getElementById('resolucion-motivo-error');
    const decisionForm = document.getElementById('resolucion-form');
    // resumen de errores arriba de cada formulario (task 183)
    const resumenEvaluacion = new ResumenValidacion('#resumenEvaluacion');
    const resumenResolucion = new ResumenValidacion('#resumenResolucion');
    const notify = texto => { notification.textContent = texto; notification.hidden = false; };
    const normalizar = (campo, valor) => campo.tipo === 'numero' && valor !== null && valor !== '' ? String(Number(valor)) : (valor || '');
    const vegetacionOtra = () => valores.vegetacion === 'Otra';
    // la descripción de la vegetación solo cuenta cuando la vegetación observada es Otra
    const aplica = campo => campo.clave !== 'vegetacionotra' || vegetacionOtra();
    const cambiado = campo => aplica(campo) && normalizar(campo, campo.declarado) !== normalizar(campo, valores[campo.clave]);
    const diferencias = () => campos.filter(cambiado);
    const campo = clave => campos.find(c => c.clave === clave);

    function asignarValor(clave, valor) {
        const control = controles.get(clave);
        if (!control) return;
        control.value = valor;
        valores[clave] = valor;
    }

    // muestra u oculta la descripción cuando la vegetación es Otra
    function actualizarVegetacionOtra() {
        const fila = document.querySelector('[data-fila="vegetacionotra"]');
        const control = controles.get('vegetacionotra');
        if (!fila || !control) return;
        fila.hidden = !vegetacionOtra();
        control.required = vegetacionOtra();
        if (fila.hidden) {
            control.setAttribute('aria-invalid', 'false');
            document.getElementById('error-vegetacionotra').hidden = true;
        }
    }

    // sin nacientes la cantidad es 0; al marcar que sí hay, se pide la cantidad
    function sincronizarNacientes(origen) {
        if (!controles.get('nacientes') || !controles.get('cantidad')) return;
        if (origen === 'nacientes') {
            if (valores.nacientes === 'No') asignarValor('cantidad', '0');
            else if (valores.nacientes === 'Sí' && Number(valores.cantidad) === 0) asignarValor('cantidad', '');
        } else if (origen === 'cantidad' && valores.cantidad !== '') {
            asignarValor('nacientes', Number(valores.cantidad) > 0 ? 'Sí' : 'No');
        }
    }

    function actualizarComparacion() {
        for (const c of campos) {
            const badge = document.querySelector(`[data-cambio="${c.clave}"] span`);
            const modificado = cambiado(c);
            badge.className = modificado ? 'evaluacion-insignia evaluacion-amarillo' : 'evaluacion-sin-cambio';
            badge.textContent = modificado ? '⚠ Modificado' : '— Sin cambios';
        }
        const cambios = diferencias();
        document.getElementById('evaluacion-diferencias-titulo').textContent = `Resumen de diferencias (${cambios.length} ${cambios.length === 1 ? 'campo modificado' : 'campos modificados'})`;
        const lista = document.getElementById('evaluacion-diferencias-lista');
        lista.replaceChildren();
        for (const c of cambios) {
            const item = document.createElement('li');
            item.textContent = `⚠ ${c.etiqueta}: ${c.declarado ?? 'Sin información'} → ${valores[c.clave] || 'Sin información'}`;
            lista.append(item);
        }
        if (!cambios.length) {
            const item = document.createElement('li');
            item.textContent = 'Sin diferencias con lo declarado.';
            lista.append(item);
        }
    }

    function actualizarResumen() {
        document.getElementById('resolucion-diferencias').textContent = `⚠ ${diferencias().length} diferencias con lo declarado`;
        for (const c of campos.filter(x => x.clave !== 'cantidad' && x.clave !== 'vegetacionotra')) {
            const valor = valores[c.clave];
            let texto = valor || 'Sin información';
            if (c.clave === 'nacientes' && valor === 'Sí') texto = `Sí (${valores.cantidad || 'Sin información'})`;
            if (c.clave === 'vegetacion' && valor === 'Otra') texto = `Otra (${valores.vegetacionotra || 'Sin información'})`;
            document.querySelector(`[data-resumen="${c.clave}"]`).textContent = texto;
            const relacionado = c.clave === 'nacientes' ? campo('cantidad') : c.clave === 'vegetacion' ? campo('vegetacionotra') : null;
            document.querySelector(`[data-resumen-cambio="${c.clave}"]`).hidden = !cambiado(c) && !(relacionado && cambiado(relacionado));
        }
        document.getElementById('resolucion-observaciones').textContent = observaciones.value || 'Sin observaciones registradas.';
        document.getElementById('resolucion-evidencias').textContent = `Evidencias adjuntas: ${evidencias.length} ${evidencias.length === 1 ? 'fotografía' : 'fotografías'}`;
    }

    function mensajeError(clave) {
        if (clave === 'hectareas') return 'Ingresa un área mayor que cero, con hasta cuatro decimales.';
        if (clave === 'cantidad') return valores.nacientes === 'Sí' ? 'Ingresa la cantidad de nacientes, de 1 a 999.' : 'Ingresa una cantidad entera, igual o mayor que cero.';
        if (clave === 'vegetacionotra') return 'Describe la vegetación observada.';
        return 'Selecciona una opción.';
    }

    // campos obligatorios (PBI 22 CA2): se marcan y no se guarda
    function validarEvaluacion(enfocar = true) {
        let primero = null;
        const errores = [];
        for (const c of campos) {
            const control = controles.get(c.clave);
            if (!aplica(c)) continue;
            let valido = control.value.trim() !== '' && control.checkValidity();
            if (valido && c.clave === 'cantidad' && valores.nacientes === 'Sí') valido = Number(control.value) >= 1;
            const error = document.getElementById(`error-${c.clave}`);
            control.setAttribute('aria-invalid', String(!valido));
            error.hidden = valido;
            error.textContent = valido ? '' : mensajeError(c.clave);
            if (!valido) errores.push({ id: `#tecnico-${c.clave}`, msg: `${c.etiqueta}: ${error.textContent}` });
            if (!valido && !primero) primero = control;
        }
        if (enfocar) {
            resumenEvaluacion.mostrar(errores);
            primero?.focus();
        }
        return !primero;
    }

    // guarda el formulario y las fotos nuevas
    async function guardar() {
        if (guardando) return false;
        guardando = true;
        const botones = [document.getElementById('evaluacion-borrador'), document.getElementById('evaluacion-continuar')];
        botones.forEach(b => { b.disabled = true; });
        const respuesta = await enviarPost(root.dataset.guardarUrl, {
            idAsignacion,
            hectareas: valores.hectareas,
            pendiente: valores.pendiente,
            rios: valores.rios,
            nacientes: valores.nacientes,
            cantidad: valores.cantidad,
            vegetacion: valores.vegetacion,
            vegetacionOtra: valores.vegetacionotra,
            suelo: valores.suelo,
            observaciones: observaciones.value,
            fotos: evidencias.filter(f => !fotosGuardadas.has(f.PublicIdCloudinary))
        });
        botones.forEach(b => { b.disabled = false; });
        guardando = false;

        if (respuesta.result !== 'ok') {
            notify(respuesta.message);
            return false;
        }
        respuesta.data.fotosGuardadas.forEach(id => fotosGuardadas.add(id));
        guardado.textContent = respuesta.data.ultimoGuardado;
        guardado.hidden = false;
        notify(respuesta.message);
        return true;
    }

    function mostrarPaso(paso, navegar = false, enfocar = true) {
        document.getElementById('paso-evaluacion').hidden = paso !== 'evaluacion';
        document.getElementById('paso-resolucion').hidden = paso !== 'resolucion';
        root.dataset.paso = paso;
        notification.hidden = true;
        if (paso === 'resolucion') actualizarResumen();
        const titulo = document.getElementById(paso === 'resolucion' ? 'resolucion-titulo' : 'evaluacion-titulo');
        document.title = `${titulo.textContent} - Semilla Digital`;
        if (navegar) history.pushState({ paso }, '', root.dataset[`${paso}Url`]);
        if (enfocar) { window.scrollTo(0, 0); titulo.focus({ preventScroll: true }); }
    }
    history.replaceState({ paso: root.dataset.paso }, '', location.href);
    window.addEventListener('popstate', () => {
        const resolucionPath = new URL(root.dataset.resolucionUrl, location.origin).pathname;
        mostrarPaso(location.pathname === resolucionPath ? 'resolucion' : 'evaluacion');
    });
    for (const c of campos) {
        controles.get(c.clave).addEventListener('input', event => {
            valores[c.clave] = event.target.value;
            if (c.clave === 'nacientes' || c.clave === 'cantidad') sincronizarNacientes(c.clave);
            if (c.clave === 'vegetacion') actualizarVegetacionOtra();
            if (event.target.getAttribute('aria-invalid') === 'true' && event.target.checkValidity() && event.target.value.trim()) {
                event.target.setAttribute('aria-invalid', 'false');
                document.getElementById(`error-${c.clave}`).hidden = true;
            }
            actualizarComparacion();
        });
    }
    document.getElementById('evaluacion-form').addEventListener('submit', async event => {
        event.preventDefault();
        if (!validarEvaluacion()) return;
        if (await guardar()) mostrarPaso('resolucion', true);
    });
    document.getElementById('volver-evaluacion').addEventListener('click', event => {
        event.preventDefault();
        mostrarPaso('evaluacion', true);
    });
    document.getElementById('evaluacion-borrador').addEventListener('click', async () => {
        if (!validarEvaluacion()) {
            notify('Completa los campos marcados antes de guardar.');
            return;
        }
        await guardar();
    });
    new ConsultaExterna({ boton: '#evaluacion-consultar', clima: '#evaluacion-clima', elevacion: '#evaluacion-elevacion', fecha: '#evaluacion-consultado', error: '#evaluacion-consulta-error' });

    // fotos guardadas que ya no están en la lista
    function guardadasQuitadas(fotos) {
        const presentes = new Set(fotos.map(f => f.PublicIdCloudinary));
        return evidencias.filter(f => fotosGuardadas.has(f.PublicIdCloudinary) && !presentes.has(f.PublicIdCloudinary));
    }

    function actualizarEvidencias(fotos) {
        const faltantes = guardadasQuitadas(fotos);
        if (faltantes.length) {
            notify('Las fotografías ya guardadas quedan como evidencia y no se pueden quitar.');
            cargaFotos.establecerFotos([...faltantes, ...fotos]);
            return;
        }
        evidencias = fotos;
        document.getElementById('evaluacion-evidencias-titulo').textContent = `Fotografías de evidencia (${fotos.length})`;
    }


    const limpiarMotivoError = () => { motivo.setAttribute('aria-invalid', 'false'); motivoError.hidden = true; resumenResolucion.limpiar(); };
    decisionForm.querySelectorAll('[name="decision"]').forEach(radio => radio.addEventListener('change', () => {
        motivo.required = decisionForm.elements.decision.value === 'rechazar';
        limpiarMotivoError();
    }));
    motivo.addEventListener('input', () => { if (motivo.value.trim()) limpiarMotivoError(); });
    decisionForm.addEventListener('submit', event => {
        event.preventDefault();
        if (!validarEvaluacion(false)) {
            mostrarPaso('evaluacion', true);
            validarEvaluacion();
            notify('Completa los valores técnicos antes de confirmar la decisión.');
            return;
        }
        const rechazar = decisionForm.elements.decision.value === 'rechazar';
        if (rechazar && !motivo.value.trim()) {
            resumenResolucion.mostrar([{ id: '#resolucion-motivo', msg: motivoError.textContent }]);
            motivo.setAttribute('aria-invalid', 'true');
            motivoError.hidden = false;
            motivo.focus();
            return;
        }
        limpiarMotivoError();
        const nombre = fixture.nombre.replace(/^Finca\s+/, '');
        document.getElementById('confirmar-decision-texto').textContent = `Decisión: ${rechazar ? 'Rechazar' : 'Aprobar'} la finca ${nombre}.`;
        bootstrap.Modal.getOrCreateInstance(modal).show();
    });
    modal.addEventListener('hidden.bs.modal', () => document.querySelector('[form="resolucion-form"]').focus());
    const botonConfirmar = document.getElementById('confirmar-decision');
    const errorConfirmar = document.getElementById('confirmar-decision-error');
    modal.addEventListener('show.bs.modal', () => { errorConfirmar.hidden = true; });
    botonConfirmar.addEventListener('click', async () => {
        botonConfirmar.disabled = true;
        errorConfirmar.hidden = true;
        // la decisión usa lo último guardado, por eso primero se guarda el formulario
        let respuesta = { result: 'error', message: 'No se pudo guardar la evaluación. Vuelva al paso anterior y revise los datos.' };
        if (await guardar()) {
            respuesta = await enviarPost(root.dataset.resolverUrl, {
                idAsignacion,
                aprobar: decisionForm.elements.decision.value !== 'rechazar',
                motivo: motivo.value.trim()
            });
        }
        if (respuesta.result === 'ok') {
            window.location.assign(root.dataset.detalleUrl);
            return;
        }
        botonConfirmar.disabled = false;
        errorConfirmar.textContent = respuesta.message;
        errorConfirmar.hidden = false;
    });

    // las fotos guardadas llegan en camelCase; el componente usa los nombres del API
    fotosListas = true;
    cargaFotos.establecerFotos(fixture.evidencias.map(f => ({
        PublicIdCloudinary: f.publicIdCloudinary, UrlSegura: f.urlSegura, NombreArchivo: f.nombreArchivo, Formato: f.formato, TamanoBytes: f.tamanoBytes
    })));

    actualizarVegetacionOtra();
    actualizarComparacion();
    mostrarPaso(root.dataset.paso, false, false);
})();
