// clima y elevación del punto registrado de una finca (detalle y evaluación del ingeniero)
// selectores: { boton, clima, elevacion, fecha, error }; el botón lleva data-finca-id
function ConsultaExterna(selectores) {
    const el = (nombre) => document.querySelector(selectores[nombre]);
    const boton = el('boton');
    if (!boton) return;

    boton.addEventListener('click', async () => {
        const error = el('error');
        error.hidden = true;
        boton.disabled = true;
        boton.textContent = 'Consultando...';
        const respuesta = await obtenerJson('/Fincas/ConsultaExterna/' + encodeURIComponent(boton.dataset.fincaId));
        boton.disabled = false;
        boton.textContent = 'Consultar';

        // si el servicio no responde se avisa y el ingeniero puede seguir con la evaluación
        if (respuesta.result !== 'ok') {
            error.textContent = respuesta.message;
            error.hidden = false;
            return;
        }
        const c = respuesta.data;
        el('clima').textContent = `${c.clima}, ${c.temperaturaC} °C, humedad ${c.humedadPct} %, lluvia ${c.precipitacionMm} mm`;
        el('elevacion').textContent = `${c.elevacionM} m`;
        el('fecha').textContent = `Consultado: ${new Date(c.fechaConsulta).toLocaleString('es-CR')}`;
    });
}
