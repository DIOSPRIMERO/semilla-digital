// gestión de usuarios
// lista, alta, edición, cambios de estado y reasignación de visitas

// el API devuelve el estado y el rol como códigos; aquí se traducen a lo que se muestra
const ESTADOS_USUARIO = {
    Activa: 'Activo',
    Inactiva: 'Inactivo',
    PendienteAprobacion: 'Pendiente de aprobación',
    PendienteVerificacion: 'Pendiente de verificación'
};
const ROLES_USUARIO = { 1: 'Propietario', 2: 'Ingeniero forestal', 3: 'Administrador' };
const CLASES_ESTADO_USUARIO = {
    Activo: 'estado-activo',
    'Pendiente de aprobación': 'estado-pendiente-aprobacion',
    'Pendiente de verificación': 'estado-pendiente-aprobacion',
    Inactivo: 'estado-inactivo'
};

function GestionUsuarios() {
    let usuarios = [];
    let paginaActual = 1;
    let usuarioSeleccionado = null;
    let enCurso = false;

    this.iniciarVista = async () => {
        $('#ddRol, #ddEstado').on('change', () => this.reiniciarListado());
        $('#txtBuscar').on('input', () => this.reiniciarListado());
        $('#frmFiltrosUsuarios').on('submit', (evento) => evento.preventDefault());
        $('#btnAnteriorUsuarios').on('click', () => { paginaActual--; this.mostrarUsuarios(); });
        $('#btnSiguienteUsuarios').on('click', () => { paginaActual++; this.mostrarUsuarios(); });
        $('#btnNuevoUsuario').on('click', () => this.abrirFormulario(null));
        $('#frmUsuario').on('submit', (evento) => { evento.preventDefault(); this.guardarUsuario(); });
        $('#tblUsuarios').on('click', '[data-accion]', (evento) => {
            const boton = $(evento.currentTarget);
            this.ejecutarAccion(boton.data('accion'), boton.data('id'));
        });
        $('#btnConfirmarDesactivar').on('click', () => this.desactivarUsuario());
        $('#btnConfirmarReasignar').on('click', () => this.reasignarVisitas());

        await this.cargarUsuarios();
    };

    this.cargarUsuarios = async () => {
        const respuesta = await obtenerJson('/Usuarios/ListarUsuarios');
        if (respuesta.result !== 'ok') {
            usuarios = [];
            mostrarMensaje(respuesta.message, 'danger');
        } else {
            usuarios = (respuesta.data || []).map((u) => ({
                id: u.id,
                nombre: u.nombre,
                correo: u.correo,
                idRol: u.idRol,
                rol: ROLES_USUARIO[u.idRol] || u.nombreRol,
                tipoDocumento: u.tipoDocumento,
                identificacion: u.identificacion,
                estado: ESTADOS_USUARIO[u.estado] || u.estado,
                visitasActivas: u.visitasActivas
            }));
        }
        this.mostrarUsuarios();
    };

    this.reiniciarListado = () => {
        paginaActual = 1;
        this.mostrarUsuarios();
    };

    this.filtrarUsuarios = () => {
        const rol = $('#ddRol').val();
        const estado = $('#ddEstado').val();
        const busqueda = $('#txtBuscar').val().trim().toLowerCase();

        return usuarios.filter((usuario) => (!rol || usuario.rol === rol)
            && (!estado || usuario.estado === estado)
            && (!busqueda || usuario.nombre.toLowerCase().includes(busqueda) || usuario.correo.toLowerCase().includes(busqueda)));
    };

    this.crearAccion = (usuario, accion, texto, clase) => `<button type="button" class="btn btn-sm ${clase}" data-accion="${accion}" data-id="${usuario.id}">${texto}</button>`;

    this.crearDetalle = (usuario) => `<a class="btn btn-sm boton-secundario" href="/Usuarios/DetalleUsuario/${usuario.id}">Ver detalle</a>`;

    this.obtenerAcciones = (usuario) => {
        if (usuario.estado === 'Pendiente de aprobación') {
            return this.crearAccion(usuario, 'aprobar', 'Aprobar', 'boton-principal')
                + ' ' + this.crearAccion(usuario, 'rechazar', 'Rechazar', 'boton-peligro');
        }

        const editar = this.crearAccion(usuario, 'editar', 'Editar', 'boton-secundario');
        if (usuario.estado === 'Inactivo') {
            return editar + ' ' + this.crearAccion(usuario, 'activar', 'Activar', 'boton-secundario');
        }

        const reasignar = usuario.visitasActivas > 0
            ? ' ' + this.crearAccion(usuario, 'reasignar', 'Reasignar visitas', 'boton-secundario')
            : '';
        return editar + reasignar + ' ' + this.crearAccion(usuario, 'desactivar', 'Desactivar', 'boton-peligro');
    };

    this.mostrarUsuarios = () => {
        const filas = this.filtrarUsuarios();
        const cuerpo = $('#tblUsuarios tbody').empty();

        paginarFilas(filas, paginaActual, 'Usuarios').forEach((usuario) => {
            cuerpo.append(`<tr>
                <td>${escaparHtml(usuario.nombre)}</td>
                <td>${escaparHtml(usuario.correo)}</td>
                <td>${escaparHtml(usuario.rol)}</td>
                <td><span class="etiqueta-estado ${CLASES_ESTADO_USUARIO[usuario.estado]}">${escaparHtml(usuario.estado)}</span></td>
                <td class="tabla-datos__acciones">${this.crearDetalle(usuario)} ${this.obtenerAcciones(usuario)}</td>
            </tr>`);
        });

        $('#divUsuariosVacio').toggleClass('d-none', filas.length > 0);
    };

    this.ejecutarAccion = (accion, idUsuario) => {
        usuarioSeleccionado = usuarios.find((usuario) => usuario.id === idUsuario);

        if (accion === 'editar') {
            this.abrirFormulario(usuarioSeleccionado);
        } else if (accion === 'aprobar') {
            this.cambiarEstado('Aprobar', 'Cuenta aprobada.');
        } else if (accion === 'rechazar') {
            this.cambiarEstado('Rechazar', 'Cuenta rechazada.');
        } else if (accion === 'activar') {
            this.cambiarEstado('Activar', 'Usuario activado.');
        } else if (accion === 'desactivar') {
            $('#lblTituloDesactivar').text('¿Desactivar a ' + usuarioSeleccionado.nombre + '?');
            bootstrap.Modal.getOrCreateInstance('#mdlDesactivarUsuario').show();
        } else if (accion === 'reasignar') {
            this.abrirReasignacion();
        }
    };

    this.cambiarEstado = async (accion, mensaje) => {
        if (enCurso) return;
        enCurso = true;
        const respuesta = await enviarPost('/Usuarios/CambiarEstado', { id: usuarioSeleccionado.id, accion: accion });
        enCurso = false;

        if (respuesta.result !== 'ok') {
            mostrarMensaje(respuesta.message, 'danger');
            return;
        }
        mostrarMensaje(mensaje, 'success');
        await this.cargarUsuarios();
    };

    this.desactivarUsuario = async () => {
        await this.cambiarEstado('Desactivar', 'Usuario desactivado.');
        bootstrap.Modal.getOrCreateInstance('#mdlDesactivarUsuario').hide();
    };

    // sin usuario crea una cuenta; al editar no se pide la contraseña
    this.abrirFormulario = (usuario) => {
        usuarioSeleccionado = usuario;
        $('#frmUsuario')[0].reset();
        limpiarErrores('frmUsuario');
        $('#divErrorUsuario').addClass('d-none');
        $('#lblTituloUsuario').text(usuario ? 'Editar usuario' : 'Nuevo usuario');
        $('#divClaveUsuario').toggleClass('d-none', usuario !== null);
        if (usuario) {
            $('#txtNombreUsuario').val(usuario.nombre);
            $('#txtCorreoUsuario').val(usuario.correo);
            $('#ddTipoDocumentoUsuario').val(usuario.tipoDocumento);
            $('#txtIdentificacionUsuario').val(usuario.identificacion);
            $('#ddRolUsuario').val(String(usuario.idRol));
        }
        bootstrap.Modal.getOrCreateInstance('#mdlUsuario').show();
    };

    this.validarFormulario = (datos) => {
        limpiarErrores('frmUsuario');
        let valido = true;
        const error = (campo, texto) => { mostrarErrorCampo(campo, texto); valido = false; };
        if (!datos.nombre) error('txtNombreUsuario', 'Ingresa el nombre.');
        if (!esCorreoValido(datos.correo)) error('txtCorreoUsuario', 'Ingresa un correo válido.');
        if (!datos.identificacion) error('txtIdentificacionUsuario', 'Ingresa la identificación.');
        if (!datos.idRol) error('ddRolUsuario', 'Elige un rol.');
        if (datos.id === 0 && !cumplePoliticaClave(datos.clave)) error('txtClaveUsuario', MENSAJE_POLITICA_CLAVE);
        return valido;
    };

    this.guardarUsuario = async () => {
        const datos = {
            id: usuarioSeleccionado ? usuarioSeleccionado.id : 0,
            idRol: Number($('#ddRolUsuario').val()),
            tipoDocumento: $('#ddTipoDocumentoUsuario').val(),
            identificacion: $('#txtIdentificacionUsuario').val().trim(),
            nombre: $('#txtNombreUsuario').val().trim(),
            correo: $('#txtCorreoUsuario').val().trim(),
            clave: $('#txtClaveUsuario').val()
        };
        if (!this.validarFormulario(datos)) return;

        const boton = $('#btnGuardarUsuario').prop('disabled', true);
        const respuesta = await enviarPost('/Usuarios/Guardar', datos);
        boton.prop('disabled', false);
        if (respuesta.result !== 'ok') {
            $('#divErrorUsuario').text(respuesta.message).removeClass('d-none');
            return;
        }
        bootstrap.Modal.getOrCreateInstance('#mdlUsuario').hide();
        mostrarMensaje(respuesta.message, 'success');
        await this.cargarUsuarios();
    };

    this.abrirReasignacion = async () => {
        limpiarErrores('frmReasignarVisitas');
        $('#txtMotivoReasignar').val('');
        $('#lblVisitasReasignar').text('Visitas activas de ' + usuarioSeleccionado.nombre + ': ' + usuarioSeleccionado.visitasActivas + '. El ingeniero que elijas debe aceptarlas.');

        const respuesta = await obtenerJson('/Usuarios/Ingenieros');
        if (respuesta.result !== 'ok') {
            mostrarMensaje(respuesta.message, 'danger');
            return;
        }
        const lista = $('#ddIngenieroDestino').empty().append($('<option>', { value: '', text: 'Elige un ingeniero' }));
        respuesta.data.filter((i) => i.id !== usuarioSeleccionado.id)
            .forEach((i) => lista.append($('<option>', { value: i.id, text: i.nombre + ' (' + i.asignacionesActivas + ' activas)' })));

        bootstrap.Modal.getOrCreateInstance('#mdlReasignarVisitas').show();
    };

    this.reasignarVisitas = async () => {
        limpiarErrores('frmReasignarVisitas');
        const destino = Number($('#ddIngenieroDestino').val());
        const motivo = $('#txtMotivoReasignar').val().trim();
        if (!destino) mostrarErrorCampo('ddIngenieroDestino', 'Elige el ingeniero destino.');
        if (!motivo) mostrarErrorCampo('txtMotivoReasignar', 'Ingresa el motivo.');
        if (!destino || !motivo) return;

        const boton = $('#btnConfirmarReasignar').prop('disabled', true);
        const respuesta = await enviarPost('/Usuarios/ReasignarVisitas',
            { idIngeniero: usuarioSeleccionado.id, idIngenieroNuevo: destino, motivo: motivo });
        boton.prop('disabled', false);
        bootstrap.Modal.getOrCreateInstance('#mdlReasignarVisitas').hide();
        mostrarMensaje(respuesta.message, respuesta.result === 'ok' ? 'success' : 'danger');
        await this.cargarUsuarios();
    };
}

document.addEventListener('DOMContentLoaded', () => {
    const vista = new GestionUsuarios();
    vista.iniciarVista();
});