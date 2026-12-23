// Botón Volver: regresa a la pantalla anterior; si no hay, sigue el enlace de respaldo (al Dashboard)
document.addEventListener('click', (evento) => {
    const enlace = evento.target.closest('[data-volver]');
    if (!enlace) return;
    try {
        if (history.length > 1 && document.referrer && new URL(document.referrer).origin === location.origin) {
            evento.preventDefault();
            history.back();
        }
    } catch (_) { /* si falla, se usa el href */ }
});