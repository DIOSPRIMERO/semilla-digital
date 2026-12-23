// mapa de solo lectura de una finca (parcial Views/Shared/_FincaMapa.cshtml)
// si Leaflet no carga se muestran las coordenadas

function mostrarMapaFinca(elemento, latitud, longitud) {
    if (!elemento || !Number.isFinite(latitud) || !Number.isFinite(longitud)) return;
    if (typeof L === 'undefined') {
        elemento.textContent = 'Coordenadas: ' + latitud + ', ' + longitud;
        return;
    }
    const punto = [latitud, longitud];
    const mapa = L.map(elemento, { scrollWheelZoom: false }).setView(punto, 13);
    L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
        maxZoom: 19,
        attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a>'
    }).addTo(mapa);
    L.marker(punto).addTo(mapa);
}

document.querySelectorAll('[data-mapa-finca]').forEach((elemento) =>
    mostrarMapaFinca(elemento, Number(elemento.dataset.latitud), Number(elemento.dataset.longitud)));
