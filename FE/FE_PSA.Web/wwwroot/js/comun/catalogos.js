// opciones activas de los catálogos para los formularios
// llenarCatalogo('#ddUsoSuelo', items, 'UsoSuelo', 'Seleccione...', porCodigo)
async function obtenerCatalogos() {
    const respuesta = await obtenerJson('/Catalogos/Activos');
    return respuesta.result === 'ok' ? respuesta.data : null;
}

// porCodigo: el valor es el código (superficie y vegetación) o la descripción (uso de suelo)
function llenarCatalogo(selector, items, catalogo, textoVacio, porCodigo) {
    const lista = $(selector).empty();
    if (textoVacio) lista.append($('<option>', { value: '', text: textoVacio }));
    items.filter((i) => i.catalogo === catalogo)
        .forEach((i) => lista.append($('<option>', { value: porCodigo ? i.codigo : i.descripcion, text: i.descripcion })));
}

// un valor que ya no está activo se agrega para no perderlo al corregir una finca
function elegirOpcion(selector, valor) {
    const lista = $(selector);
    if (valor && lista.find('option').filter((_, o) => o.value === valor).length === 0)
        lista.append($('<option>', { value: valor, text: valor }));
    lista.val(valor);
}
