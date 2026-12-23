// reporte de auditoría (solo lectura)
// los filtros vienen de /Reportes/FiltrosAuditoria y los registros de /Reportes/DatosAuditoria;
// el servidor agrega el rol y la cuenta de la sesión antes de llamar al API

const DIAS_PREDETERMINADOS = 30;

function ReporteAuditoria() {
    let registros = [];
    let paginaActual = 1;
    let consulta = 0;

    this.iniciarVista = async () => {
        // por defecto, los últimos 30 días
        const hoy = new Date();
        const inicio = new Date(hoy);
        inicio.setDate(hoy.getDate() - DIAS_PREDETERMINADOS);
        $('#txtFechaDesde').val(this.formatearFecha(inicio));
        $('#txtFechaHasta').val(this.formatearFecha(hoy));

        $('#txtFechaDesde, #txtFechaHasta, #ddUsuario, #ddTipoAccion').on('change', () => this.cargarRegistros());
        $('#frmFiltrosAuditoria').on('submit', (evento) => evento.preventDefault());
        $('#btnAnteriorAuditoria').on('click', () => { paginaActual--; this.mostrarRegistros(); });
        $('#btnSiguienteAuditoria').on('click', () => { paginaActual++; this.mostrarRegistros(); });

        await this.cargarFiltros();
        this.cargarRegistros();
    };

    // Date a yyyy-mm-dd, en hora local
    this.formatearFecha = (fecha) => {
        const mes = String(fecha.getMonth() + 1).padStart(2, '0');
        const dia = String(fecha.getDate()).padStart(2, '0');
        return `${fecha.getFullYear()}-${mes}-${dia}`;
    };

    this.cargarFiltros = async () => {
        const respuesta = await obtenerJson('/Reportes/FiltrosAuditoria');
        if (respuesta.result !== 'ok') {
            mostrarMensaje(respuesta.message, 'danger');
            return;
        }
        respuesta.data.usuarios.forEach((usuario) => $('#ddUsuario').append($('<option>', { value: usuario.id, text: usuario.nombre })));
        respuesta.data.acciones.forEach((accion) => $('#ddTipoAccion').append($('<option>', { value: accion.valor, text: accion.texto })));
    };

    this.validarFechas = (desde, hasta) => {
        limpiarErrores('frmFiltrosAuditoria');
        if (desde && hasta && desde > hasta) {
            mostrarErrorCampo('txtFechaHasta', 'Debe ser igual o posterior a la fecha desde.');
            return false;
        }
        return true;
    };

    // todos los filtros se aplican juntos (PBI 46 CA1)
    this.cargarRegistros = async () => {
        const desde = $('#txtFechaDesde').val();
        const hasta = $('#txtFechaHasta').val();
        paginaActual = 1;
        ocultarMensaje();

        if (!this.validarFechas(desde, hasta)) {
            registros = [];
            this.mostrarRegistros();
            return;
        }

        const parametros = new URLSearchParams();
        if (desde) parametros.set('desde', desde);
        if (hasta) parametros.set('hasta', hasta);
        if ($('#ddUsuario').val()) parametros.set('idCuenta', $('#ddUsuario').val());
        if ($('#ddTipoAccion').val()) parametros.set('accion', $('#ddTipoAccion').val());

        // si el usuario cambia otro filtro antes de que responda, se usa solo la última consulta
        const numero = ++consulta;
        const respuesta = await obtenerJson('/Reportes/DatosAuditoria?' + parametros.toString());
        if (numero !== consulta) return;

        if (respuesta.result !== 'ok') {
            registros = [];
            mostrarMensaje(respuesta.message, 'danger');
        } else {
            registros = respuesta.data;
            // aviso cuando se alcanzó el máximo de registros
            if (respuesta.message && respuesta.message.startsWith('Se muestran')) mostrarMensaje(respuesta.message, 'info');
        }
        this.mostrarRegistros();
    };

    this.mostrarRegistros = () => {
        const cuerpo = $('#tblAuditoria tbody').empty();

        paginarFilas(registros, paginaActual, 'Auditoria').forEach((registro) => {
            cuerpo.append(`<tr>
                <td>${escaparHtml(registro.fecha + ' ' + registro.hora)}</td>
                <td>${escaparHtml(registro.usuario)}</td>
                <td>${escaparHtml(registro.rol)}</td>
                <td>${escaparHtml(registro.accion)}</td>
                <td>${escaparHtml(registro.entidad)}</td>
            </tr>`);
        });

        $('#divAuditoriaVacia').toggleClass('d-none', registros.length > 0);
    };
}

document.addEventListener('DOMContentLoaded', () => {
    const vista = new ReporteAuditoria();
    vista.iniciarVista();
});
