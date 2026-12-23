-- tasks 85 y 89: comparación entre la declaración del dueño y la versión técnica
-- usa AsignacionVisita, DeclaracionDueno, Propiedad, CuentaAcceso y VersionTecnica, no cambia tablas
-- errores propios del 51821 al 51822

-- devuelve en una fila lo declarado, lo evaluado y quién registró cada versión
-- si todavía no hay versión técnica, esas columnas vienen en NULL
-- @IdRolConsulta: 1 dueño, 2 ingeniero, 3 administrador
CREATE OR ALTER PROCEDURE dbo.SP_OBTENER_COMPARACION_EVALUACION
    @IdAsignacion     INT,
    @IdCuentaConsulta INT,
    @IdRolConsulta    INT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @IdIngeniero INT;
    DECLARE @IdDueno INT;

    SELECT @IdIngeniero = a.IdCuentaIngeniero,
           @IdDueno = p.IdCuentaDueno
    FROM dbo.AsignacionVisita a
    INNER JOIN dbo.DeclaracionDueno d ON d.Id = a.IdDeclaracion
    INNER JOIN dbo.Propiedad p ON p.Id = d.IdPropiedad
    WHERE a.Id = @IdAsignacion;

    IF @IdIngeniero IS NULL
        THROW 51821, 'La visita no existe.', 1;

    -- el dueño solo consulta sus fincas y el ingeniero solo sus visitas
    IF (@IdRolConsulta = 1 AND @IdDueno <> @IdCuentaConsulta)
       OR (@IdRolConsulta = 2 AND @IdIngeniero <> @IdCuentaConsulta)
        THROW 51822, 'No tiene permiso para consultar esta evaluación.', 1;

    SELECT a.Id AS IdAsignacion,
           p.Id AS IdPropiedad,
           d.Id AS IdDeclaracion,
           d.NumeroEnvio,
           cd.Nombre AS NombreDueno,
           d.FechaEnvio,
           ci.Nombre AS NombreIngeniero,
           d.Hectareas,
           d.PendienteDeclarada,
           d.TieneRiosQuebradas,
           d.CantidadNacientes,
           d.TipoVegetacion,
           d.VegetacionOtra,
           d.UsoSuelo,
           v.Id AS IdVersionTecnica,
           v.HectareasValidadas,
           v.PendienteValidada,
           v.TieneRiosQuebradasValidado,
           v.CantidadNacientesValidada,
           v.TipoVegetacionValidada,
           v.VegetacionOtraValidada,
           v.UsoSueloValidado,
           v.TieneDiscrepancias,
           v.Resultado,
           v.FechaEvaluacion
    FROM dbo.AsignacionVisita a
    INNER JOIN dbo.DeclaracionDueno d ON d.Id = a.IdDeclaracion
    INNER JOIN dbo.Propiedad p ON p.Id = d.IdPropiedad
    INNER JOIN dbo.CuentaAcceso cd ON cd.Id = p.IdCuentaDueno
    INNER JOIN dbo.CuentaAcceso ci ON ci.Id = a.IdCuentaIngeniero
    LEFT JOIN dbo.VersionTecnica v ON v.IdAsignacion = a.Id
    WHERE a.Id = @IdAsignacion;
END
GO
