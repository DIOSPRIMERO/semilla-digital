'use strict';

// componente compartido de carga de fotos (registro, correccion y evaluacion)
// uso: const carga = new CargaFotos('#cargaFotos', { nombreFinca: () => '...', alCambiar: (fotos) => {} });
//      carga.obtenerFotos() devuelve el arreglo con las 5 claves del contrato de fotos
function CargaFotos(selector, opciones) {
    const config = opciones || {};
    const raiz = document.querySelector(selector);
    if (!raiz) return;
    let fotos = [];

    const escapar = (texto) => String(texto == null ? '' : texto)
        .replace(/[&<>"']/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));

    const miniatura = (url) => String(url).replace('/upload/', '/upload/c_fill,w_160,h_120,q_auto/');

    // el widget no pide texto alternativo: se genera al mostrar la foto
    const textoAlternativo = (indice) => {
        const finca = config.nombreFinca ? String(config.nombreFinca() || '').trim() : '';
        return 'Fotografía ' + (indice + 1) + ' de la finca' + (finca ? ' ' + finca : '');
    };

    const mostrarError = (mensaje) => {
        const caja = raiz.querySelector('.carga-fotos__error');
        caja.textContent = mensaje || '';
        caja.classList.toggle('d-none', !mensaje);
    };

    const renderizar = () => {
        raiz.querySelector('.carga-fotos__cantidad').textContent = fotos.length;
        raiz.querySelector('.carga-fotos__lista').innerHTML = fotos.map((f, i) => `
            <div class="foto-adjunta" data-indice="${i}">
                <img src="${escapar(miniatura(f.UrlSegura))}" alt="${escapar(textoAlternativo(i))}" />
                <div class="foto-adjunta__datos"><div class="foto-adjunta__nombre">${escapar(f.NombreArchivo)}</div></div>
                <button type="button" class="btn btn-sm boton-secundario carga-fotos__quitar" aria-label="Eliminar ${escapar(f.NombreArchivo)}">Eliminar</button>
            </div>`).join('');
        if (config.alCambiar) config.alCambiar(fotos.map((f) => ({ ...f })));
    };

    raiz.querySelector('.carga-fotos__abrir').addEventListener('click', () => {
        mostrarError('');
        SubirImagenService.abrir({
            maxArchivos: CLOUDINARY_MAX_FOTOS - fotos.length,
            alSubir: (foto) => {
                if (fotos.length < CLOUDINARY_MAX_FOTOS) {
                    fotos.push(foto);
                    renderizar();
                }
            },
            alError: mostrarError
        });
    });

    raiz.querySelector('.carga-fotos__lista').addEventListener('click', (evento) => {
        const boton = evento.target.closest('.carga-fotos__quitar');
        if (!boton) return;
        fotos.splice(Number(boton.closest('.foto-adjunta').dataset.indice), 1);
        renderizar();
    });

    this.obtenerFotos = () => fotos.map((f) => ({ ...f }));
    this.establecerFotos = (lista) => {
        fotos = (lista || []).slice(0, CLOUDINARY_MAX_FOTOS);
        renderizar();
    };
    this.vaciar = () => this.establecerFotos([]);
    this.textoAlternativo = textoAlternativo;
    renderizar();
}
