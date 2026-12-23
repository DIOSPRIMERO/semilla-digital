// Mis visitas: aceptar o rechazar una asignación del administrador
// llama a /Visitas/Responder; el servidor agrega el rol y la cuenta de la sesión
(() => {
    'use strict';

    const modal = document.getElementById('rechazar-visita-modal');
    const form = document.getElementById('rechazar-visita-form');
    const motivo = document.getElementById('rechazo-motivo');
    const error = document.getElementById('rechazo-error');
    const notification = document.getElementById('cola-notificacion');
    if (!modal || !form || !motivo || !error || !notification) return;
    let finca = '';
    let idAsignacion = 0;

    const notify = text => {
        notification.textContent = text;
        notification.hidden = false;
    };

    const clearError = () => {
        motivo.setAttribute('aria-invalid', 'false');
        error.hidden = true;
    };

    // recarga para que la visita aparezca con su nuevo estado (o desaparezca si se rechazó)
    const recargar = () => setTimeout(() => window.location.reload(), 1500);

    document.querySelectorAll('[data-accion="aceptar"]').forEach(boton => {
        boton.addEventListener('click', async () => {
            boton.disabled = true;
            const respuesta = await enviarPost('/Visitas/Responder', {
                idAsignacion: Number(boton.dataset.asignacionId),
                acepta: true
            });
            notify(respuesta.message);
            if (respuesta.result === 'ok') recargar();
            else boton.disabled = false;
        });
    });

    modal.addEventListener('show.bs.modal', event => {
        finca = event.relatedTarget?.dataset.fincaNombre || '';
        idAsignacion = Number(event.relatedTarget?.dataset.asignacionId || 0);
        form.reset();
        clearError();
        document.getElementById('rechazo-finca').textContent = `${finca} · asignada por el administrador.`;
    });
    modal.addEventListener('shown.bs.modal', () => motivo.focus());
    modal.addEventListener('hidden.bs.modal', () => {
        form.reset();
        clearError();
    });
    motivo.addEventListener('input', () => {
        if (motivo.value.trim()) clearError();
    });
    form.addEventListener('submit', async event => {
        event.preventDefault();
        if (!motivo.value.trim()) {
            motivo.setAttribute('aria-invalid', 'true');
            error.hidden = false;
            motivo.focus();
            return;
        }

        const boton = form.querySelector('button[type="submit"]');
        boton.disabled = true;
        const respuesta = await enviarPost('/Visitas/Responder', {
            idAsignacion,
            acepta: false,
            motivo: motivo.value.trim()
        });
        boton.disabled = false;

        bootstrap.Modal.getInstance(modal)?.hide();
        notify(respuesta.message);
        if (respuesta.result === 'ok') recargar();
    });
})();
