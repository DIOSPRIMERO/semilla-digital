// datos de finca que comparten Mis fincas y el detalle de finca

// el API devuelve la fecha en UTC; se muestra en hora de Costa Rica (UTC-6)
function fechaCostaRica(textoUtc) {
    const fecha = new Date(new Date(textoUtc).getTime() - 6 * 60 * 60 * 1000);
    const dos = (numero) => String(numero).padStart(2, '0');
    return `${dos(fecha.getUTCDate())}/${dos(fecha.getUTCMonth() + 1)}/${fecha.getUTCFullYear()}`;
}

// estado de la base de datos -> texto y clase
const ESTADOS_FINCA = {
    PendienteEvaluacion: { texto: 'Pendiente de evaluación', clase: 'estado-pendiente-evaluacion' },
    Asignada: { texto: 'Asignada', clase: 'dueno-estado-asignada' },
    EnEvaluacion: { texto: 'En evaluación', clase: 'dueno-estado-en-evaluacion' },
    Aprobada: { texto: 'Aprobada', clase: 'dueno-estado-aprobada' },
    Rechazada: { texto: 'Rechazada', clase: 'dueno-estado-rechazada' },
    Activa: { texto: 'Activa', clase: 'dueno-estado-activa' },
    Inactiva: { texto: 'Inactiva', clase: 'dueno-estado-inactiva' }
};
