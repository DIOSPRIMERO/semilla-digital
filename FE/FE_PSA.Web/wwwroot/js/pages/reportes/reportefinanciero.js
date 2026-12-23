// reporte financiero por ubicación (solo administrador)
// los meses vienen de /Reportes/PeriodosFinanciero y los montos de /Reportes/DatosFinanciero;
// el servidor agrega el rol y la cuenta de la sesión antes de llamar al API
// cada fila es un distrito: los totales de cantón y provincia son la suma de esas filas (PBI 45 CA2)

function formatearMonto(monto) {
    return '₡' + Math.round(monto).toLocaleString('es-CR');
}

// mes actual en Costa Rica (UTC-6, sin horario de verano)
function mesActualCostaRica() {
    const ahora = new Date(Date.now() - 6 * 60 * 60 * 1000);
    return { anio: ahora.getUTCFullYear(), mes: ahora.getUTCMonth() + 1 };
}

function ReporteFinanciero() {
    let filasMes = [];     // todos los distritos del mes, para llenar las listas de ubicación
    let consulta = 0;

    this.iniciarVista = async () => {
        $('#ddMes, #ddAnio').on('change', () => this.cargarMes());
        $('#ddProvincia').on('change', () => {
            this.cargarCantones();
            this.mostrarReporte();
        });
        $('#ddCanton').on('change', () => {
            this.cargarDistritos();
            this.mostrarReporte();
        });
        $('#ddDistrito').on('change', () => this.mostrarReporte());
        $('#frmFiltrosFinanciero').on('submit', (evento) => evento.preventDefault());

        await this.cargarPeriodos();
        this.cargarMes();
    };

    // años con pagos y, por defecto, el mes más reciente que tenga pagos (o el mes actual)
    this.cargarPeriodos = async () => {
        const actual = mesActualCostaRica();
        const respuesta = await obtenerJson('/Reportes/PeriodosFinanciero');
        const periodos = respuesta.result === 'ok' ? respuesta.data : [];
        if (respuesta.result !== 'ok') mostrarMensaje(respuesta.message, 'danger');

        const anios = new Set(periodos.map((periodo) => periodo.anio));
        anios.add(actual.anio);
        [...anios].sort((a, b) => b - a)
            .forEach((anio) => $('#ddAnio').append($('<option>', { value: anio, text: anio })));

        const inicial = periodos.length > 0 ? periodos[0] : actual;   // vienen del más reciente al más antiguo
        $('#ddAnio').val(String(inicial.anio));
        $('#ddMes').val(String(inicial.mes));
    };

    // al cambiar de mes se consultan todos los distritos y se reinician los filtros de ubicación
    this.cargarMes = async () => {
        ocultarMensaje();
        const numero = ++consulta;
        const respuesta = await obtenerJson(`/Reportes/DatosFinanciero?anio=${$('#ddAnio').val()}&mes=${$('#ddMes').val()}`);
        if (numero !== consulta) return;

        filasMes = respuesta.result === 'ok' ? respuesta.data : [];
        if (respuesta.result !== 'ok') mostrarMensaje(respuesta.message, 'danger');

        this.llenarLista('ddProvincia', 'Todas', filasMes.map((fila) => fila.provincia));
        this.cargarCantones();
        this.mostrarFilas(filasMes);
    };

    this.llenarLista = (idLista, textoTodos, valores) => {
        const lista = $('#' + idLista).empty().append($('<option>', { value: '', text: textoTodos }));
        [...new Set(valores)].sort((a, b) => a.localeCompare(b, 'es'))
            .forEach((valor) => lista.append($('<option>', { value: valor, text: valor })));
    };

    this.cargarCantones = () => {
        const provincia = $('#ddProvincia').val();
        const filas = filasMes.filter((fila) => fila.provincia === provincia);
        this.llenarLista('ddCanton', 'Todos', filas.map((fila) => fila.canton));
        $('#ddCanton').prop('disabled', !provincia);
        this.cargarDistritos();
    };

    this.cargarDistritos = () => {
        const provincia = $('#ddProvincia').val();
        const canton = $('#ddCanton').val();
        const filas = filasMes.filter((fila) => fila.provincia === provincia && fila.canton === canton);
        this.llenarLista('ddDistrito', 'Todos', filas.map((fila) => fila.distrito));
        $('#ddDistrito').prop('disabled', !canton);
    };

    // aplica los filtros de ubicación en el API (provincia, luego cantón, luego distrito)
    this.mostrarReporte = async () => {
        ocultarMensaje();
        const parametros = new URLSearchParams({ anio: $('#ddAnio').val(), mes: $('#ddMes').val() });
        if ($('#ddProvincia').val()) parametros.set('provincia', $('#ddProvincia').val());
        if ($('#ddCanton').val()) parametros.set('canton', $('#ddCanton').val());
        if ($('#ddDistrito').val()) parametros.set('distrito', $('#ddDistrito').val());

        const numero = ++consulta;
        const respuesta = await obtenerJson('/Reportes/DatosFinanciero?' + parametros.toString());
        if (numero !== consulta) return;

        if (respuesta.result !== 'ok') {
            mostrarMensaje(respuesta.message, 'danger');
            this.mostrarFilas([]);
            return;
        }
        this.mostrarFilas(respuesta.data);
    };

    this.mostrarFilas = (filas) => {
        const totalMonto = filas.reduce((total, fila) => total + fila.monto, 0);
        const totalFincas = filas.reduce((total, fila) => total + fila.fincas, 0);
        const promedio = totalFincas > 0 ? totalMonto / totalFincas : 0;

        $('#lblMontoTotal').text(formatearMonto(totalMonto));
        $('#lblFincasConPago').text(totalFincas);
        $('#lblPromedioFinca').text(formatearMonto(promedio));
        $('#lblTotalFincas').text(totalFincas);
        $('#lblTotalMonto').text(formatearMonto(totalMonto));

        const cuerpo = $('#tblFinanciero tbody').empty();
        filas.forEach((fila) => {
            cuerpo.append(`<tr>
                <td>${escaparHtml(fila.provincia)}</td>
                <td>${escaparHtml(fila.canton)}</td>
                <td>${escaparHtml(fila.distrito)}</td>
                <td class="text-end">${escaparHtml(fila.fincas)}</td>
                <td class="text-end">${escaparHtml(formatearMonto(fila.monto))}</td>
            </tr>`);
        });

        this.mostrarGrafico(filas);
        $('#divResultadosFinancieros').toggleClass('d-none', filas.length === 0);
        $('#divFinancieroVacio').toggleClass('d-none', filas.length > 0);
    };

    this.mostrarGrafico = (filas) => {
        const totales = new Map();
        filas.forEach((fila) => totales.set(fila.provincia, (totales.get(fila.provincia) || 0) + fila.monto));

        const maximo = Math.max(0, ...totales.values());
        const grafico = $('#divGraficoProvincias').empty();

        totales.forEach((monto, provincia) => {
            const pista = $('<div>', { class: 'grafico-pista' })
                .append($('<div>', { class: 'grafico-barra' }).css('width', (maximo > 0 ? monto / maximo * 100 : 0) + '%'));

            grafico.append($('<div>', { class: 'grafico-fila' })
                .append($('<span>').text(provincia))
                .append(pista)
                .append($('<span>', { class: 'grafico-monto' }).text(formatearMonto(monto))));
        });
    };
}

document.addEventListener('DOMContentLoaded', () => {
    const vista = new ReporteFinanciero();
    vista.iniciarVista();
});
