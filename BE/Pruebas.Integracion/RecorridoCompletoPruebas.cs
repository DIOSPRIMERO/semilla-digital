using static Pruebas.Integracion.ConfiguracionPruebas;

namespace Pruebas.Integracion;

// una finca de principio a fin: declaración, visita, evaluación, decisión y plan de pago
public sealed class RecorridoCompletoPruebas
{
    [FactBaseDatos]
    public async Task FincaAprobada_LlegaAPlanDePagoActivo()
    {
        using var api = new ApiConBase();
        using var dueno = await api.Sesion(CorreoPropietario);
        using var ingeniero = await api.Sesion(CorreoIngeniero);
        using var admin = await api.Sesion(CorreoAdministrador);

        var finca = await RegistrarFinca(dueno, "Finca de prueba");
        var asignacion = await Evaluar(ingeniero, finca);
        await ingeniero.Enviar("/api/Visita/RegistrarResolucion", new { idAsignacion = asignacion, resultado = "Aprobada" });

        var aprobada = await admin.Leer($"/api/ConsultaFinca/{finca}");
        Assert.Equal("Aprobada", aprobada.GetProperty("estado").GetString());
        var version = aprobada.GetProperty("plan").GetProperty("idVersionTecnica").GetInt32();

        await admin.Enviar("/api/Pago/generacion-planes", new { idPropiedad = finca, idVersionTecnica = version });
        var activa = await admin.Leer($"/api/ConsultaFinca/{finca}");
        Assert.Equal("Activa", activa.GetProperty("estado").GetString());
        Assert.Equal("Activo", activa.GetProperty("plan").GetProperty("estado").GetString());
        Assert.True(activa.GetProperty("plan").GetProperty("pagoMensual").GetDecimal() > 0);
    }

    [FactBaseDatos]
    public async Task FincaRechazada_SePuedeCorregirYReenviar()
    {
        using var api = new ApiConBase();
        using var dueno = await api.Sesion(CorreoPropietario);
        using var ingeniero = await api.Sesion(CorreoIngeniero);

        var finca = await RegistrarFinca(dueno, "Finca por corregir");
        var asignacion = await Evaluar(ingeniero, finca);
        await ingeniero.Enviar("/api/Visita/RegistrarResolucion",
            new { idAsignacion = asignacion, resultado = "Rechazada", motivoRechazo = "El área no coincide." });
        var resultado = await dueno.Leer($"/api/Finca/{finca}/evaluacion");
        Assert.Equal("El área no coincide.", resultado.GetProperty("motivoRechazo").GetString());

        await RegistrarFinca(dueno, "Finca por corregir", finca);
        var envios = await dueno.Leer($"/api/Finca/{finca}/declaraciones");
        Assert.Equal(2, envios.GetArrayLength());
        Assert.Equal(2, envios[0].GetProperty("numeroEnvio").GetInt32());
    }

    private static async Task<int> RegistrarFinca(HttpClient dueno, string nombre, int? idPropiedad = null)
    {
        var datos = await dueno.Enviar("/api/Finca/EnviarDeclaracion", new
        {
            idPropiedad,
            nombre,
            hectareas = 12.5,
            latitud = 9.65,
            longitud = -84.02,
            direccion = "1 km al norte de la escuela",
            provincia = "San José",
            canton = "Dota",
            distrito = "Santa María",
            pendienteDeclarada = "Inclinada",
            tieneRiosQuebradas = true,
            cantidadNacientes = 1,
            tipoVegetacion = "BosqueSecundario",
            usoSuelo = "Conservación",
            fotos = Array.Empty<object>()
        });
        return datos.GetProperty("idPropiedad").GetInt32();
    }

    // toma la visita y guarda la versión técnica; devuelve la asignación
    private static async Task<int> Evaluar(HttpClient ingeniero, int finca)
    {
        var visita = await ingeniero.Enviar($"/api/Cola/{finca}/Tomar");
        var asignacion = visita.GetProperty("idAsignacion").GetInt32();
        await ingeniero.Enviar($"/api/Evaluacion/{asignacion}", new
        {
            hectareasValidadas = 11,
            pendienteValidada = "Inclinada",
            tieneRiosQuebradasValidado = true,
            cantidadNacientesValidada = 1,
            tipoVegetacionValidada = "BosqueSecundario",
            usoSueloValidado = "Conservación",
            observaciones = "Se recorrió el perímetro."
        });
        return asignacion;
    }
}
