// llamadas a las acciones del propio sitio (no al API directo): el servidor agrega el rol y la cuenta
// devuelven siempre { result, data, message }

const MENSAJE_SIN_CONEXION_SITIO = 'No se pudo conectar con el servidor. Intente de nuevo.';

function tokenAntifalsificacion() {
    return document.querySelector('input[name="__RequestVerificationToken"]')?.value || '';
}

async function enviarPost(url, datos) {
    try {
        const respuesta = await fetch(url, {
            method: 'POST',
            credentials: 'same-origin',
            headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': tokenAntifalsificacion() },
            body: JSON.stringify(datos || {})
        });
        if (respuesta.redirected || !respuesta.ok) return { result: 'error', message: MENSAJE_SIN_CONEXION_SITIO };
        return await respuesta.json();
    } catch {
        return { result: 'error', message: MENSAJE_SIN_CONEXION_SITIO };
    }
}

async function obtenerJson(url) {
    try {
        const respuesta = await fetch(url, { credentials: 'same-origin', headers: { 'Accept': 'application/json' } });
        if (respuesta.redirected || !respuesta.ok) return { result: 'error', message: MENSAJE_SIN_CONEXION_SITIO };
        return await respuesta.json();
    } catch {
        return { result: 'error', message: MENSAJE_SIN_CONEXION_SITIO };
    }
}
