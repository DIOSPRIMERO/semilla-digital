// detalle de finca del administrador: activar el plan de una finca aprobada
$('#btnActivarPlan').on('click', async function () {
    const boton = $(this).prop('disabled', true);
    const respuesta = await enviarPost('/PagosAdmin/Activar', {
        idPropiedad: boton.data('propiedad'),
        idVersionTecnica: boton.data('version')
    });
    if (respuesta.result !== 'ok') {
        boton.prop('disabled', false);
        mostrarMensaje(respuesta.message, 'danger');
        return;
    }
    window.location.reload();
});
