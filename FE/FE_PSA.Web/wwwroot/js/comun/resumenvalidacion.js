// resumen de validación de un formulario (parcial Views/Shared/_ResumenValidacion.cshtml)
// errores: [{ id: '#txtNombre', msg: 'Ingresa el nombre de la finca.' }]
// marca cada campo con error (is-invalid y aria-invalid) y cada mensaje enfoca su campo
function ResumenValidacion(selector) {
    const raiz = document.querySelector(selector);
    if (!raiz) throw new Error('ResumenValidacion: no se encontró ' + selector);

    const lista = raiz.querySelector('.resumen-validacion__lista');
    const formulario = raiz.closest('form') || document;

    function limpiar() {
        formulario.querySelectorAll('.is-invalid').forEach((campo) => campo.classList.remove('is-invalid'));
        formulario.querySelectorAll('[aria-invalid]').forEach((campo) => campo.removeAttribute('aria-invalid'));
        lista.replaceChildren();
        raiz.hidden = true;
    }

    function crearItem(error, campo) {
        const item = document.createElement('li');
        const enlace = document.createElement('a');
        enlace.href = '#';
        enlace.className = 'resumen-validacion__enlace';
        enlace.textContent = error.msg;
        enlace.addEventListener('click', (evento) => {
            evento.preventDefault();
            if (campo) campo.focus();
        });
        item.appendChild(enlace);
        return item;
    }

    this.limpiar = limpiar;

    // devuelve true si no hay errores
    this.mostrar = function (errores) {
        limpiar();
        if (!Array.isArray(errores) || errores.length === 0) return true;

        lista.replaceChildren(...errores.map((error) => {
            const campo = document.querySelector(error.id);
            if (campo) {
                campo.classList.add('is-invalid');
                campo.setAttribute('aria-invalid', 'true');
            }
            return crearItem(error, campo);
        }));
        raiz.hidden = false;
        raiz.focus();
        return false;
    };
}
