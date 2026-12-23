// activa o desactiva el mes según el período
(() => {
    'use strict';
    const form = document.getElementById('reporte-filtros');
    if (!form) return;
    const mes = document.getElementById('reporte-mes');
    const actualizarPeriodo = () => { mes.disabled = form.elements.periodo.value === 'anual'; };
    form.querySelectorAll('[name="periodo"]').forEach(radio => radio.addEventListener('change', actualizarPeriodo));
    actualizarPeriodo();
})();
