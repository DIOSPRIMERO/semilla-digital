// cola de fincas del ingeniero: filtros, tomar visita y avisos
// tomar visita llama a /Fincas/Tomar/{id}; el servidor agrega el rol y la cuenta de la sesión
(() => {
    'use strict';
    const notification = document.getElementById('cola-notificacion');
    const modal = document.getElementById('tomar-visita-modal');
    if (!notification) return;
    let selectedId = '';

    const notify = text => {
        notification.textContent = text;
        notification.hidden = false;
    };

    // filtros de la cola (en el navegador, sobre las fincas cargadas)
    const filtros = ['provincia', 'canton', 'distrito']
        .map(nombre => ({ nombre, lista: document.getElementById('cola-' + nombre) }))
        .filter(f => f.lista);
    const filas = () => Array.from(document.querySelectorAll('tr[data-finca-id]'));

    const actualizarTotal = () => {
        const todas = filas();
        const visibles = todas.filter(fila => !fila.hidden).length;
        const total = document.getElementById('cola-total');
        if (total) total.textContent = `Mostrando ${visibles} de ${todas.length}`;
        const vacia = document.getElementById('cola-vacia');
        if (vacia) vacia.hidden = visibles > 0;
    };

    const aplicarFiltros = () => {
        filas().forEach(fila => {
            fila.hidden = filtros.some(f => f.lista.value && fila.dataset[f.nombre] !== f.lista.value);
        });
        actualizarTotal();
    };
    filtros.forEach(f => f.lista.addEventListener('change', aplicarFiltros));

    // la lista llega ordenada por fecha de registro
    const porRegistro = filas();
    document.getElementById('cola-orden')?.addEventListener('change', event => {
        const orden = event.target.value === 'hectareas'
            ? [...porRegistro].sort((a, b) => Number(b.dataset.hectareas) - Number(a.dataset.hectareas))
            : porRegistro;
        orden.filter(fila => fila.isConnected).forEach(fila => fila.parentElement.appendChild(fila));
    });

    if (!modal) return;

    modal.addEventListener('show.bs.modal', event => {
        const trigger = event.relatedTarget;
        if (!trigger) return;
        selectedId = trigger.dataset.fincaId;
        document.getElementById('tomar-visita-pregunta').textContent =
            `¿Deseas asumir la evaluación de ${trigger.dataset.fincaNombre} (${trigger.dataset.fincaCanton}, ${trigger.dataset.fincaDistrito})?`;
    });

    document.getElementById('tomar-visita-confirmar').addEventListener('click', async () => {
        const boton = document.getElementById('tomar-visita-confirmar');
        boton.disabled = true;
        const respuesta = await enviarPost(`/Fincas/Tomar/${encodeURIComponent(selectedId)}`);
        boton.disabled = false;

        notify(respuesta.message);
        if (respuesta.result === 'ok') {
            // la finca sale de la cola; en el detalle se lleva a Mis visitas
            const fila = document.querySelector(`tr[data-finca-id="${CSS.escape(selectedId)}"]`);
            if (fila) {
                fila.remove();
                actualizarTotal();
            } else {
                window.location.href = '/Visitas';
            }
        } else if (respuesta.message && respuesta.message.includes('Actualice la lista')) {
            // otro ingeniero la tomó primero: se quita de la lista para no volver a intentarlo
            document.querySelector(`tr[data-finca-id="${CSS.escape(selectedId)}"]`)?.remove();
            actualizarTotal();
        }
    });
})();
