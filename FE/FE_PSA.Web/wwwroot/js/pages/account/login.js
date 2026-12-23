// inicio de sesión: revisa los campos antes de enviar el formulario (task 183)

function Login() {

    this.iniciarVista = () => {
        $('#frmLogin').on('submit', (evento) => {
            if (!this.validarFormulario()) {
                evento.preventDefault();
            }
        });
    };

    // marca los errores y devuelve si el formulario está bien
    this.validarFormulario = () => {
        limpiarErrores('frmLogin');
        let esValido = true;

        if (!esCorreoValido($('#txtCorreo').val().trim())) {
            mostrarErrorCampo('txtCorreo', 'Ingrese un correo válido, por ejemplo usuario@correo.com.');
            esValido = false;
        }
        if ($('#txtClave').val() === '') {
            mostrarErrorCampo('txtClave', 'Ingrese su contraseña.');
            esValido = false;
        }

        if (!esValido) {
            $('#frmLogin [aria-invalid="true"]').first().trigger('focus');
        }
        return esValido;
    };
}

document.addEventListener('DOMContentLoaded', () => {
    const vista = new Login();
    vista.iniciarVista();
});
