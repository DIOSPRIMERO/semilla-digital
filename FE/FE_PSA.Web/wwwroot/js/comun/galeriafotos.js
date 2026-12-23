// galería de solo lectura de las fotografías de una finca (dueño, ingeniero y administrador)
// se usa con el parcial Views/Shared/_GaleriaFotos.cshtml
// cada foto: { numero, url, textoAlternativo }; sin url se muestra un marcador
// solo se muestran URLs de Cloudinary, igual que valida el API
const GALERIA_PREFIJO_CLOUDINARY = 'https://res.cloudinary.com/';
const GALERIA_MAXIMO_FOTOS = 10;

function GaleriaFotos(selector) {
    const raiz = document.querySelector(selector);
    if (!raiz) throw new Error('GaleriaFotos: no se encontró ' + selector);

    const lblCantidad = raiz.querySelector('.galeria-fotos__cantidad');
    const mensajeVacio = raiz.querySelector('.galeria-fotos__vacio');
    const lista = raiz.querySelector('.galeria-fotos__lista');

    // el modal va al final del body para que ninguna tarjeta lo recorte
    const modal = document.getElementById(raiz.id + 'Modal');
    if (modal.parentElement !== document.body) document.body.appendChild(modal);
    const modalTitulo = modal.querySelector('.modal-title');
    const modalImagen = modal.querySelector('.galeria-fotos__grande');
    const modalMarcador = modal.querySelector('.galeria-fotos__marcador');
    const modalTexto = modal.querySelector('.galeria-fotos__texto');

    function crear(etiqueta, clase, texto) {
        const el = document.createElement(etiqueta);
        if (clase) el.className = clase;
        if (texto !== undefined) el.textContent = texto;
        return el;
    }

    // miniatura o imagen grande optimizada por Cloudinary; null si la URL no es válida
    function urlOptimizada(url, transformacion) {
        if (typeof url !== 'string' || !url.startsWith(GALERIA_PREFIJO_CLOUDINARY)) return null;
        return url.replace('/upload/', '/upload/' + transformacion + '/');
    }

    function textoAlternativo(foto) {
        return foto.textoAlternativo || ('Fotografía ' + foto.numero + ' de la finca');
    }

    function ampliar(foto, total) {
        const grande = urlOptimizada(foto.url, 'c_limit,w_1200,q_auto');
        modalTitulo.textContent = 'Fotografía ' + foto.numero + ' de ' + total;
        modalImagen.hidden = !grande;
        modalMarcador.hidden = !!grande;
        if (grande) {
            modalImagen.src = grande;
            modalImagen.alt = textoAlternativo(foto);
        }
        modalTexto.textContent = 'Texto alternativo: ' + textoAlternativo(foto);
        bootstrap.Modal.getOrCreateInstance(modal).show();
    }

    function crearItem(foto, total) {
        const item = crear('li', 'galeria-fotos__item');
        const boton = crear('button', 'galeria-fotos__miniatura');
        boton.type = 'button';
        boton.setAttribute('aria-label', 'Ampliar fotografía ' + foto.numero + ' de ' + total);

        const marcador = crear('div', 'galeria-fotos__marcador', 'Fotografía ' + foto.numero);
        const miniatura = urlOptimizada(foto.url, 'c_fill,w_320,h_240,q_auto');
        if (miniatura) {
            const img = crear('img');
            img.src = miniatura;
            img.alt = textoAlternativo(foto);
            img.loading = 'lazy';
            // si la imagen no carga se deja el marcador en su lugar
            img.addEventListener('error', () => img.replaceWith(marcador));
            boton.appendChild(img);
        } else {
            boton.appendChild(marcador);
        }
        boton.addEventListener('click', () => ampliar(foto, total));

        item.appendChild(boton);
        item.appendChild(crear('div', 'galeria-fotos__pie', 'Texto alternativo: ' + textoAlternativo(foto)));
        return item;
    }

    // recibe la lista de fotos y vuelve a pintar la galería (lista vacía = caso sin fotos)
    this.establecer = function (fotos) {
        const datos = (Array.isArray(fotos) ? fotos : [])
            .slice(0, GALERIA_MAXIMO_FOTOS)
            .map((f, i) => ({ numero: f.numero || i + 1, url: f.url, textoAlternativo: f.textoAlternativo }));

        lblCantidad.textContent = datos.length;
        lista.replaceChildren(...datos.map(f => crearItem(f, datos.length)));
        lista.hidden = datos.length === 0;
        mensajeVacio.hidden = datos.length > 0;
    };

    this.establecer([]);
}
