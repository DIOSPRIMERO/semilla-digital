// simulador de pago (dueño): el cálculo lo hace el API con los parámetros vigentes
const formatearColones = (monto) => '₡' + Math.round(monto).toString().replace(/\B(?=(\d{3})+(?!\d))/g, ' ');
const formatearPorcentaje = (porcentaje) => (porcentaje === null ? '—' : (porcentaje >= 0 ? '+' : '') + Number(porcentaje) + ' %');

function SimuladorPago() {
    this.iniciarVista = async () => {
        $('#frmSimulador').on('submit', (evento) => {
            evento.preventDefault();
            this.calcular();
        });

        const catalogos = await obtenerCatalogos();
        if (!catalogos) {
            this.mostrarErrores(['No se pudieron cargar las opciones. Recargue la página.']);
            $('#btnCalcular').prop('disabled', true);
            return;
        }
        llenarCatalogo('#ddSuperficie', catalogos, 'Superficie', '', true);
        llenarCatalogo('#ddVegetacion', catalogos, 'Vegetacion', '', true);
        this.calcular();
    };

    this.mostrarErrores = (errores) => {
        $('#divErroresSimulador').toggleClass('d-none', errores.length === 0).html(errores.map((e) => escaparHtml(e)).join('<br>'));
    };

    this.validar = () => {
        const errores = [];
        const hectareas = parseFloat($('#txtHectareas').val());
        const nacientes = Number($('#txtNacientes').val());
        if (!(hectareas > 0)) errores.push('Las hectáreas deben ser un número mayor a 0.');
        if ($('#txtNacientes').val() === '' || !Number.isInteger(nacientes) || nacientes < 0) errores.push('La cantidad de nacientes debe ser un entero de 0 o más.');
        return errores;
    };

    this.calcular = async () => {
        const errores = this.validar();
        this.mostrarErrores(errores);
        if (errores.length > 0) return;

        const boton = $('#btnCalcular').prop('disabled', true);
        const respuesta = await enviarPost('/Simulador/Calcular', {
            hectareas: parseFloat($('#txtHectareas').val()),
            pendiente: $('#ddSuperficie').val(),
            vegetacion: $('#ddVegetacion').val(),
            tieneRiosQuebradas: $('input[name="rios"]:checked').val() === 'si',
            cantidadNacientes: Number($('#txtNacientes').val())
        });
        boton.prop('disabled', false);
        if (respuesta.result !== 'ok') {
            this.mostrarErrores([respuesta.message]);
            return;
        }
        this.mostrarResultado(respuesta.data);
    };

    this.mostrarResultado = (c) => {
        const b = c.bonificaciones;
        const d = c.deducciones;
        const rios = $('input[name="rios"]:checked').val() === 'si';
        const filas = [
            ['Pago base', c.hectareasAplicadas + ' ha × ' + formatearColones(c.tarifaAplicada), null, c.pagoBase],
            ['Tipo de vegetación', $('#ddVegetacion option:selected').text(), b.vegetacion.porcentaje, b.vegetacion.monto],
            ['Ríos o quebradas', rios ? 'Sí' : 'No', b.riosQuebradas.porcentaje, b.riosQuebradas.monto],
            ['Nacientes', String(b.nacientes.cantidad), b.nacientes.porcentaje, b.nacientes.monto],
            ['Tipo de superficie', $('#ddSuperficie option:selected').text(), b.pendiente.porcentaje, b.pendiente.monto]
        ];
        if (b.montoReduccionPorTope > 0)
            filas.push(['Reducción por tope', 'Máximo ' + Number(b.topePct) + ' %', b.porcentajeReconocido - b.porcentajeCalculado, -b.montoReduccionPorTope]);
        filas.push(['Monto bruto', 'Pago base + bonificaciones', null, d.montoBruto]);
        filas.push(['Deducción de la plataforma', '', -d.plataformaPct, -d.montoPlataforma]);
        filas.push(['Deducción del ingeniero', '', -d.ingenieroPct, -d.montoIngeniero]);

        const cuerpo = $('#tblResultadoSimulador tbody').empty();
        filas.forEach(([concepto, detalle, porcentaje, monto]) => {
            cuerpo.append(`<tr>
                <td>${escaparHtml(concepto)}</td>
                <td>${escaparHtml(detalle)}</td>
                <td>${formatearPorcentaje(porcentaje)}</td>
                <td>${monto < 0 ? '-' : ''}${formatearColones(Math.abs(monto))}</td>
            </tr>`);
        });
        cuerpo.append(`<tr class="fila-total">
            <td>Pago mensual estimado</td><td>Monto neto</td><td>—</td><td>${formatearColones(d.montoNeto)}</td>
        </tr>`);

        // el aviso solo aparece si el tope recortó las bonificaciones
        $('#divAvisoTope')
            .toggleClass('d-none', b.montoReduccionPorTope <= 0)
            .text('Se aplicó el tope: las bonificaciones suman ' + Number(b.porcentajeCalculado) + ' % y el máximo es ' + Number(b.topePct) + ' %.');
    };
}

document.addEventListener('DOMContentLoaded', () => new SimuladorPago().iniciarVista());
