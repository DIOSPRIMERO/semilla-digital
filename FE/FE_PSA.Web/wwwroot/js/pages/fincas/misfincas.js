// mis fincas (dueño)
// las fincas vienen de api/Finca/Mias (por FincasController.ListarMisFincas)

function MisFincas() {
    let fincas = [];
    let paginaActual = 1;
    let huboError = false;

    this.iniciarVista = () => {
        $('#frmFiltrosMisFincas').on('submit', (evento) => evento.preventDefault());
        $('#ddEstado').on('change', () => { paginaActual = 1; this.mostrarFincas(); });
        $('#txtBuscar').on('input', () => { paginaActual = 1; this.mostrarFincas(); });
        $('#btnAnteriorMisFincas').on('click', () => { paginaActual--; this.mostrarFincas(); });
        $('#btnSiguienteMisFincas').on('click', () => { paginaActual++; this.mostrarFincas(); });

        this.cargarFincas();
    };

    this.cargarFincas = async () => {
        Object.keys(ESTADOS_FINCA).forEach((clave) => {
            $('#ddEstado').append($('<option>', { value: clave, text: ESTADOS_FINCA[clave].texto }));
        });

        const respuesta = await obtenerJson('/Fincas/ListarMisFincas');
        huboError = respuesta.result !== 'ok';
        if (huboError) {
            fincas = [];
            $('#divMensajeMisFincas').text(respuesta.message || 'No fue posible consultar las fincas.').removeClass('d-none');
        } else {
            $('#divMensajeMisFincas').addClass('d-none');
            fincas = (respuesta.data || []).map((f) => ({
                id: String(f.idPropiedad),
                nombre: f.nombre || `Finca ${f.idPropiedad}`,
                ubicacion: [f.canton, f.distrito].filter(Boolean).join(', ') || f.provincia || '—',
                areaHectareas: f.hectareas === null || f.hectareas === undefined ? '—' : String(Number(f.hectareas)),
                fechaRegistro: fechaCostaRica(f.fechaRegistro),
                estado: f.estado
            }));
        }
        this.mostrarFincas();
    };

    this.filtrarFincas = () => {
        const estado = $('#ddEstado').val();
        const texto = $('#txtBuscar').val().trim().toLowerCase();
        return fincas
            .filter((finca) => !estado || finca.estado === estado)
            .filter((finca) => !texto || (finca.nombre + ' ' + finca.ubicacion).toLowerCase().includes(texto))
            .sort((a, b) => convertirFecha(a.fechaRegistro) - convertirFecha(b.fechaRegistro));
    };

    this.mostrarFincas = () => {
        const filas = this.filtrarFincas();
        const cuerpo = $('#tblMisFincas tbody').empty();
        const urlRegistrar = $('#tblMisFincas').data('url-registrar');
        const urlDetalle = $('#tblMisFincas').data('url-detalle');

        paginarFilas(filas, paginaActual, 'MisFincas').forEach((finca) => {
            const estado = ESTADOS_FINCA[finca.estado] || { texto: finca.estado, clase: '' };
            // una finca rechazada se corrige y se reenvía; las demás solo se consultan
            const accion = finca.estado === 'Rechazada'
                ? `<a class="btn btn-sm boton-principal" href="${escaparHtml(urlRegistrar)}?reenvio=${escaparHtml(finca.id)}">Corregir y reenviar</a>`
                : `<a class="btn btn-sm boton-secundario" href="${escaparHtml(urlDetalle)}?id=${escaparHtml(finca.id)}">Ver detalle</a>`;
            cuerpo.append(`<tr>
                <td><a href="${escaparHtml(urlDetalle)}?id=${escaparHtml(finca.id)}">${escaparHtml(finca.nombre)}</a></td>
                <td>${escaparHtml(finca.ubicacion)}</td>
                <td>${escaparHtml(finca.areaHectareas)}</td>
                <td>${escaparHtml(finca.fechaRegistro)}</td>
                <td><span class="etiqueta-estado ${estado.clase}">${escaparHtml(estado.texto)}</span></td>
                <td class="tabla-datos__acciones">${accion}</td>
            </tr>`);
        });

        // si falló la consulta no se dice que no hay fincas: se muestra el aviso de error
        const sinFincas = fincas.length === 0;
        $('#divSinFincas').toggleClass('d-none', !sinFincas || huboError);
        $('#frmFiltrosMisFincas, #divTablaMisFincas').toggleClass('d-none', sinFincas);
        $('#divSinResultados').toggleClass('d-none', sinFincas || filas.length > 0);
    };
}

document.addEventListener('DOMContentLoaded', () => {
    const vista = new MisFincas();
    vista.iniciarVista();
});
