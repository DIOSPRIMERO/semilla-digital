namespace AppLogic;

public static class ValidacionDeducciones
{
    public static void Validar(decimal? plataforma, decimal? ingeniero)
    {
        var porcentajePlataforma = ValidarPorcentaje(plataforma, "plataforma");
        var porcentajeIngeniero = ValidarPorcentaje(ingeniero, "ingeniero");
        if (porcentajePlataforma + porcentajeIngeniero > 100m)
            throw new ArgumentException("La suma de las deducciones no puede superar 100 %.");
    }

    private static decimal ValidarPorcentaje(decimal? porcentaje, string concepto)
    {
        if (porcentaje is null or < 0 or > 100)
            throw new ArgumentException($"La deducción de {concepto} es obligatoria y debe estar entre 0 y 100 %.");
        if (decimal.Round(porcentaje.Value, 4) != porcentaje.Value)
            throw new ArgumentException($"La deducción de {concepto} admite hasta cuatro decimales.");
        return porcentaje.Value;
    }
}
