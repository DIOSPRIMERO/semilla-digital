using DataAccess.Crud;
using DTO;
using Microsoft.Data.SqlClient;
using System.ComponentModel.DataAnnotations;

namespace AppLogic;

public class DeclaracionVersionTecnicaManager : IDeclaracionVersionTecnicaManager
{
    public VersionTecnicaResultado Guardar(int idCuentaIngeniero, VersionTecnicaRequest datos)
    {
        ValidarCuenta(idCuentaIngeniero);
        NormalizarYValidar(datos);

        return Ejecutar(() => new DeclaracionVersionTecnicaCrud().Guardar(idCuentaIngeniero, datos));
    }

    internal static void NormalizarYValidar(VersionTecnicaRequest datos)
    {
        ArgumentNullException.ThrowIfNull(datos);

        datos.PendienteValidada = TextoOpcional(datos.PendienteValidada, "la pendiente");
        datos.TipoVegetacionValidada = TextoOpcional(datos.TipoVegetacionValidada, "la vegetación");
        datos.UsoSueloValidado = TextoOpcional(datos.UsoSueloValidado, "el uso del suelo");
        datos.VegetacionOtraValidada = TextoOpcional(datos.VegetacionOtraValidada, "la descripción de la vegetación");
        datos.Observaciones = string.IsNullOrWhiteSpace(datos.Observaciones)
            ? null : datos.Observaciones.Trim();

        Validator.ValidateObject(datos, new ValidationContext(datos), true);

        if (datos.HectareasValidadas is decimal hectareas && decimal.Round(hectareas, 4) != hectareas)
            throw new ArgumentException("Las hectáreas admiten como máximo cuatro decimales.");

        // Si se selecciona Otra expresamente, debe acompañarse de su descripción.
        // Cuando ambos campos se omiten, SQL valida los valores efectivos conservados.
        if (datos.TipoVegetacionValidada == "Otra" && datos.VegetacionOtraValidada is null)
            throw new ArgumentException("Describa la vegetación cuando selecciona Otra.");

    }

    public List<VersionTecnicaResultado> Historial(int idCuentaAcceso, int idPropiedad)
    {
        ValidarCuenta(idCuentaAcceso);
        if (idPropiedad <= 0)
            throw new ArgumentException("Indique una propiedad válida.");

        return Ejecutar(() => new DeclaracionVersionTecnicaCrud().Historial(idCuentaAcceso, idPropiedad));
    }

    private static void ValidarCuenta(int cuenta)
    {
        if (cuenta <= 0)
            throw new ArgumentException("Se requiere una cuenta válida.");
    }

    private static string? TextoOpcional(string? valor, string campo)
    {
        if (valor is null) return null;
        if (string.IsNullOrWhiteSpace(valor))
            throw new ArgumentException($"Debe indicar {campo}; no puede contener solo espacios.");
        return valor.Trim();
    }

    internal static T Ejecutar<T>(Func<T> operacion)
    {
        try
        {
            return operacion();
        }
        catch (SqlException ex) when (ex.Number is >= 53701 and <= 53707 or >= 51801 and <= 51807 or 51830 or 51831)
        {
            var mensaje = ex.Number switch
            {
                53701 => "La cuenta debe estar activa y tener el rol requerido.",
                53702 => "No existe la asignación o la propiedad consultada.",
                53703 => "No tiene permiso para acceder a esta visita.",
                53704 => "La visita o la propiedad no están habilitadas para guardar la evaluación.",
                53705 => "La asignación no corresponde a la última declaración de la propiedad.",
                53706 => "La evaluación ya está resuelta y no puede modificarse.",
                51801 => "La visita no existe.",
                51802 => "Esta visita está asignada a otro ingeniero.",
                51803 => "La visita no permite registrar una resolución.",
                51804 => "La evaluación ya tiene una decisión definitiva y no puede modificarse.",
                51805 => "La decisión debe ser Aprobada o Rechazada.",
                51806 => "Indique un motivo de rechazo válido, de hasta 1000 caracteres.",
                51807 => "Guarde primero la versión técnica de esta visita antes de resolverla.",
                51830 => "No hay una configuración de pago vigente para esta aprobación.",
                51831 => "Hay más de una configuración de pago vigente para esta aprobación.",
                _ => "Revise los datos técnicos y la descripción de la vegetación Otra."
            };
            throw new VersionTecnicaException(ex.Number, mensaje, ex);
        }
    }
}
