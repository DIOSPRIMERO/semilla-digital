-- task 131: reporte del ingeniero con filtro mensual o anual
-- usa AsignacionVisita, VersionTecnica, DeclaracionDueno y Propiedad, no cambia tablas

-- fincas que el ingeniero ya aprobó o rechazó en el año, y si viene @Mes solo ese mes
CREATE OR ALTER PROCEDURE dbo.SP_OBTENER_REPORTE_INGENIERO
    @IdCuentaIngeniero INT,
    @Anio              INT,
    @Mes               INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    -- FechaEvaluacion se guarda en UTC; el período se calcula en hora de Costa Rica (UTC-6)
    DECLARE @InicioCR DATETIME2(3) = DATEFROMPARTS(@Anio, COALESCE(@Mes, 1), 1);
    DECLARE @FinCR DATETIME2(3) = DATEADD(MONTH, CASE WHEN @Mes IS NULL THEN 12 ELSE 1 END, @InicioCR);

    SELECT p.Id AS IdPropiedad,
           COALESCE(p.Nombre, N'Finca ' + CAST(p.Id AS NVARCHAR(10))) AS Finca,
           d.Provincia,
           d.Canton,
           d.Distrito,
           d.Hectareas,
           v.FechaEvaluacion,
           v.Resultado
    FROM dbo.AsignacionVisita a
    INNER JOIN dbo.VersionTecnica v ON v.IdAsignacion = a.Id
    INNER JOIN dbo.DeclaracionDueno d ON d.Id = a.IdDeclaracion
    INNER JOIN dbo.Propiedad p ON p.Id = d.IdPropiedad
    WHERE a.IdCuentaIngeniero = @IdCuentaIngeniero
      AND v.Resultado IN ('Aprobada', 'Rechazada')
      AND v.FechaEvaluacion >= DATEADD(HOUR, 6, @InicioCR)
      AND v.FechaEvaluacion < DATEADD(HOUR, 6, @FinCR)
    ORDER BY v.FechaEvaluacion DESC;
END
GO
