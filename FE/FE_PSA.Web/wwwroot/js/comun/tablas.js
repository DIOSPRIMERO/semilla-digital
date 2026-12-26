// helpers para las tablas
const FILAS_POR_PAGINA = 5;

// devuelve las filas de la página y actualiza la paginación
// prefijo: lo común de los ids, ej. 'ColaFincas'
function paginarFilas(filas, pagina, prefijo) {
    const total = filas.length;
    const inicio = total === 0 ? 0 : (pagina - 1) * FILAS_POR_PAGINA;
    const fin = Math.min(inicio + FILAS_POR_PAGINA, total);
    $('#lblPaginacion' + prefijo).text(total === 0 ? '' : 'Mostrando ' + (inicio + 1) + '–' + fin + ' de ' + total);
    $('#btnAnterior' + prefijo).prop('disabled', pagina <= 1);
    $('#btnSiguiente' + prefijo).prop('disabled', fin >= total);
    return filas.slice(inicio, fin);
}

// escapa el texto antes de meterlo en el HTML; las comillas también, porque se usa dentro de atributos
function escaparHtml(texto) {
    return String(texto == null ? '' : texto)
        .replace(/[&<>"']/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
}

// dd/mm/aaaa a Date para poder ordenar
function convertirFecha(textoFecha) {
    const [dia, mes, anio] = textoFecha.split('/').map(Number);
    return new Date(anio, mes - 1, dia);
}
