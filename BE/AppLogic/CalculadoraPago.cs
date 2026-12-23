using DTO;

namespace AppLogic;

public static class CalculadoraPago
{
    private const decimal MaximoImporteSql = 99999999999999999.99m;

    public static CalculoPago Calcular(decimal? hectareasAplicables, string? vegetacionValidada,
        bool? tieneRiosQuebradas, int? cantidadNacientes, string? pendienteValidada, ConfiguracionPago configuracion)
    {
        var pagoBase = CalcularPagoBase(hectareasAplicables, configuracion);
        var bonificaciones = CalcularBonificaciones(pagoBase, vegetacionValidada,
            tieneRiosQuebradas, cantidadNacientes, pendienteValidada, configuracion);
        var deducciones = CalcularDeducciones(pagoBase + bonificaciones.MontoReconocido, configuracion);

        return new CalculoPago(configuracion.Id, hectareasAplicables!.Value, configuracion.TarifaPorHectarea,
            pagoBase, bonificaciones, deducciones);
    }

    public static decimal CalcularPagoBase(decimal? hectareasAplicables, ConfiguracionPago configuracion)
    {
        ArgumentNullException.ThrowIfNull(configuracion);

        if (hectareasAplicables is not decimal hectareas ||
            hectareas <= 0 || hectareas > 99999999.9999m || decimal.Round(hectareas, 4) != hectareas)
        {
            throw new ArgumentException("Indique un área positiva con hasta cuatro decimales.",
                nameof(hectareasAplicables));
        }

        var tarifa = configuracion.TarifaPorHectarea;
        if (tarifa <= 0 || tarifa > 999999999999999.9999m || decimal.Round(tarifa, 4) != tarifa)
        {
            throw new ArgumentException("La tarifa debe ser positiva y caber en DECIMAL(19,4).",
                nameof(configuracion));
        }

        var pagoBase = decimal.Round(hectareas * tarifa, 2, MidpointRounding.AwayFromZero);
        ValidarImporteSql(pagoBase, "pago base");
        return pagoBase;
    }

    public static BonificacionPago CalcularVegetacion(
        decimal pagoBase, string? vegetacionValidada, ConfiguracionPago configuracion)
    {
        ArgumentNullException.ThrowIfNull(configuracion);
        var porcentaje = vegetacionValidada switch
        {
            "BosquePrimario" => configuracion.BonificacionBosquePrimarioPct,
            "BosqueSecundario" => configuracion.BonificacionBosqueSecundarioPct,
            "Plantacion" => configuracion.BonificacionPlantacionPct,
            "Otra" => 0m,
            _ => throw new ArgumentException("Indique el tipo de vegetación validado.", nameof(vegetacionValidada))
        };
        return CalcularBonificacion(pagoBase, 1, porcentaje, "bono por vegetación");
    }

    public static (BonificacionPago RiosQuebradas, BonificacionPago Nacientes) CalcularRecursosHidricos(
        decimal pagoBase, bool? tieneRiosQuebradas, int? cantidadNacientes, ConfiguracionPago configuracion)
    {
        ArgumentNullException.ThrowIfNull(configuracion);
        if (tieneRiosQuebradas is null)
            throw new ArgumentException("Indique si hay ríos o quebradas.", nameof(tieneRiosQuebradas));
        if (cantidadNacientes is not int nacientes || nacientes < 0)
            throw new ArgumentException("Indique una cantidad válida de nacientes.", nameof(cantidadNacientes));

        return (
            CalcularBonificacion(pagoBase, 1, tieneRiosQuebradas.Value ? configuracion.BonificacionRiosQuebradasPct : 0m, "bono por ríos o quebradas"),
            CalcularBonificacion(pagoBase, nacientes, configuracion.BonificacionPorNacientePct, "bono por nacientes"));
    }

    private static BonificacionPago CalcularBonificacion(decimal pagoBase, int cantidad, decimal porcentajeUnitario,
        string concepto)
    {
        if (pagoBase < 0m || decimal.Round(pagoBase, 2) != pagoBase)
            throw new ArgumentException("El pago base debe ser no negativo y tener hasta dos decimales.", nameof(pagoBase));
        if (pagoBase > MaximoImporteSql)
            throw new OverflowException("El pago base excede la capacidad de DECIMAL(19,2).");
        if (porcentajeUnitario is < 0m or > 100m || decimal.Round(porcentajeUnitario, 4) != porcentajeUnitario)
            throw new ArgumentException("El porcentaje unitario debe estar entre 0 y 100 con hasta cuatro decimales.");

        var porcentaje = cantidad * porcentajeUnitario;
        var monto = decimal.Round(pagoBase * (porcentaje / 100m), 2, MidpointRounding.AwayFromZero);
        ValidarImporteSql(monto, concepto);
        return new BonificacionPago(cantidad, porcentajeUnitario, porcentaje, monto);
    }

    public static DesgloseBonificacionesPago CalcularBonificaciones(decimal pagoBase, string? vegetacionValidada,
        bool? tieneRiosQuebradas, int? cantidadNacientes, string? pendienteValidada, ConfiguracionPago configuracion)
    {
        ArgumentNullException.ThrowIfNull(configuracion);
        var pendientePct = pendienteValidada switch
        {
            "Plana" => 0m,
            "Inclinada" => configuracion.BonificacionPendienteInclinadaPct,
            "MuyInclinada" => configuracion.BonificacionPendienteMuyInclinadaPct,
            _ => throw new ArgumentException("Indique la categoría de pendiente validada.", nameof(pendienteValidada))
        };
        var tope = configuracion.TopeBonificacionPct;
        if (tope is < 0m or > 100m || decimal.Round(tope, 4) != tope)
            throw new ArgumentException("El tope debe estar entre 0 y 100 con hasta cuatro decimales.", nameof(configuracion));

        var vegetacion = CalcularVegetacion(pagoBase, vegetacionValidada, configuracion);
        var agua = CalcularRecursosHidricos(pagoBase, tieneRiosQuebradas, cantidadNacientes, configuracion);
        var pendiente = CalcularBonificacion(pagoBase, 1, pendientePct, "bono por pendiente");

        var porcentaje = vegetacion.Porcentaje + agua.RiosQuebradas.Porcentaje + agua.Nacientes.Porcentaje
            + pendiente.Porcentaje;
        var reconocido = Math.Min(porcentaje, tope);
        var sinTope = decimal.Round(pagoBase * (porcentaje / 100m), 2, MidpointRounding.AwayFromZero);
        var conTope = decimal.Round(pagoBase * (reconocido / 100m), 2, MidpointRounding.AwayFromZero);
        var sumaLineas = vegetacion.Monto + agua.RiosQuebradas.Monto + agua.Nacientes.Monto + pendiente.Monto;
        var reduccionPorTope = sinTope - conTope;
        var ajusteRedondeo = sinTope - sumaLineas;
        ValidarImporteSql(ajusteRedondeo, "ajuste de redondeo de bonificaciones");
        ValidarImporteSql(-reduccionPorTope, "ajuste por tope");
        ValidarImporteSql(sinTope, "total de bonificaciones sin tope");
        ValidarImporteSql(conTope, "total de bonificaciones reconocidas");

        return new DesgloseBonificacionesPago(vegetacion, agua.RiosQuebradas, agua.Nacientes, pendiente,
            porcentaje, tope, reconocido, sinTope, conTope, reduccionPorTope, ajusteRedondeo);
    }

    private static void ValidarImporteSql(decimal importe, string concepto)
    {
        if (importe is < -MaximoImporteSql or > MaximoImporteSql)
            throw new OverflowException($"El importe de {concepto} excede el rango de DECIMAL(19,2).");
    }

    public static DesgloseDeduccionesPago CalcularDeducciones(decimal montoBruto, ConfiguracionPago configuracion)
    {
        ArgumentNullException.ThrowIfNull(configuracion);
        if (montoBruto < 0m || decimal.Round(montoBruto, 2) != montoBruto)
            throw new ArgumentException("El importe bruto debe ser no negativo y tener hasta dos decimales.", nameof(montoBruto));
        ValidarImporteSql(montoBruto, "monto bruto");

        var plataformaPct = configuracion.DeduccionPlataformaPct;
        var ingenieroPct = configuracion.DeduccionIngenieroPct;
        ValidacionDeducciones.Validar(plataformaPct, ingenieroPct);

        var total = decimal.Round(montoBruto * ((plataformaPct + ingenieroPct) / 100m), 2,
            MidpointRounding.AwayFromZero);
        var plataforma = decimal.Round(montoBruto * (plataformaPct / 100m), 2, MidpointRounding.AwayFromZero);
        var ingenieroIndividual = decimal.Round(montoBruto * (ingenieroPct / 100m), 2, MidpointRounding.AwayFromZero);
        var ingeniero = total - plataforma;

        return new DesgloseDeduccionesPago(montoBruto, plataformaPct, ingenieroPct, plataforma,
            ingeniero, ingeniero - ingenieroIndividual, total, montoBruto - total);
    }
}
