-- tareas 64 y 66: consulta del propietario (solo lectura, no modifica datos)
-- 1) SP_LISTAR_PROPIEDADES_DUENO: fincas de un propietario con su estado vigente
-- 2) SP_OBTENER_RESULTADO_EVALUACION_DUENO: resultado de la evaluación resuelta más reciente de una finca suya
-- Ejecutar el script completo; los dos usan CREATE OR ALTER, así que se puede volver a correr sin problema.

CREATE OR ALTER PROCEDURE dbo.SP_LISTAR_PROPIEDADES_DUENO
    @IdCuentaDueno INT
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (
        SELECT 1 FROM dbo.CuentaAcceso c JOIN dbo.Rol r ON r.Id = c.IdRol
        WHERE c.Id = @IdCuentaDueno AND c.Estado = 'Activa' AND r.Nombre = N'Propietario'
    )
        THROW 51609, 'Se requiere una cuenta Activa con rol Propietario.', 1;

    SELECT p.Id AS IdPropiedad, p.Nombre, p.Estado, p.FechaRegistro,
           d.Hectareas, d.Provincia, d.Canton, d.Distrito, d.Direccion
    FROM dbo.Propiedad p
    OUTER APPLY (
        SELECT TOP 1 x.Hectareas, x.Provincia, x.Canton, x.Distrito, x.Direccion
        FROM dbo.DeclaracionDueno x
        WHERE x.IdPropiedad = p.Id
        ORDER BY x.NumeroEnvio DESC, x.Id DESC
    ) d
    WHERE p.IdCuentaDueno = @IdCuentaDueno
    ORDER BY p.FechaRegistro DESC, p.Id DESC;
END;
GO

CREATE OR ALTER PROCEDURE dbo.SP_OBTENER_RESULTADO_EVALUACION_DUENO
    @IdCuentaDueno INT,
    @IdPropiedad INT
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (
        SELECT 1 FROM dbo.CuentaAcceso c JOIN dbo.Rol r ON r.Id = c.IdRol
        WHERE c.Id = @IdCuentaDueno AND c.Estado = 'Activa' AND r.Nombre = N'Propietario'
    )
        THROW 51609, 'Se requiere una cuenta Activa con rol Propietario.', 1;

    IF NOT EXISTS (SELECT 1 FROM dbo.Propiedad WHERE Id = @IdPropiedad AND IdCuentaDueno = @IdCuentaDueno)
        THROW 51610, 'La propiedad no esta disponible para esta cuenta.', 1;

    -- la evaluación resuelta más reciente; si todavía no hay ninguna, no devuelve filas
    SELECT TOP 1
           v.Id AS IdVersionTecnica, v.Resultado, v.FechaEvaluacion, ing.Nombre AS Ingeniero,
           v.MotivoRechazo, v.Observaciones, v.TieneDiscrepancias,
           d.Hectareas AS HectareasDeclaradas, v.HectareasValidadas,
           d.PendienteDeclarada, v.PendienteValidada,
           d.TieneRiosQuebradas AS TieneRiosQuebradasDeclarado, v.TieneRiosQuebradasValidado,
           d.CantidadNacientes AS CantidadNacientesDeclarada, v.CantidadNacientesValidada,
           d.TipoVegetacion AS TipoVegetacionDeclarado, v.TipoVegetacionValidada,
           d.VegetacionOtra AS VegetacionOtraDeclarada, v.VegetacionOtraValidada,
           d.UsoSuelo AS UsoSueloDeclarado, v.UsoSueloValidado,
           (SELECT e.TipoEvidencia, e.UrlSegura, e.NombreArchivo, e.Formato, e.Observacion
            FROM dbo.Evidencia e
            WHERE e.IdVersionTecnica = v.Id ORDER BY e.Id FOR JSON PATH) AS EvidenciasJson
    FROM dbo.VersionTecnica v
    JOIN dbo.AsignacionVisita a ON a.Id = v.IdAsignacion
    JOIN dbo.DeclaracionDueno d ON d.Id = a.IdDeclaracion
    JOIN dbo.CuentaAcceso ing ON ing.Id = a.IdCuentaIngeniero
    WHERE d.IdPropiedad = @IdPropiedad AND v.Resultado IS NOT NULL
    ORDER BY v.FechaEvaluacion DESC, v.Id DESC;
END;
GO
