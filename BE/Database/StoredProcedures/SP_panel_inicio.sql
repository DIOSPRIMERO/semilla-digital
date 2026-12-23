/* =====================================================================
   Panel de inicio (Dashboard) de cada rol. Solo lectura.
   El mes se calcula en hora de Costa Rica (UTC-6).
   Error 52501: la cuenta no está activa o no tiene el rol esperado.
   ===================================================================== */
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE dbo.SP_VERIFICAR_CUENTA_ROL
    @IdCuentaAcceso INT,
    @Rol NVARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (
        SELECT 1 FROM dbo.CuentaAcceso AS c JOIN dbo.Rol AS r ON r.Id = c.IdRol
        WHERE c.Id = @IdCuentaAcceso AND c.Estado = 'Activa' AND r.Nombre = @Rol
    )
        THROW 52501, 'La cuenta no esta activa o no tiene permiso para esta consulta.', 1;
END;
GO

CREATE OR ALTER PROCEDURE dbo.SP_OBTENER_PANEL_ADMINISTRADOR
    @IdCuentaAcceso INT
AS
BEGIN
    SET NOCOUNT ON;
    EXEC dbo.SP_VERIFICAR_CUENTA_ROL @IdCuentaAcceso, N'Administrador';

    DECLARE @Hoy DATE = CONVERT(DATE, DATEADD(HOUR, -6, SYSUTCDATETIME()));
    DECLARE @Periodo DATE = DATEFROMPARTS(YEAR(@Hoy), MONTH(@Hoy), 1);

    SELECT
        (SELECT COUNT(*) FROM dbo.CuentaAcceso AS c JOIN dbo.Rol AS r ON r.Id = c.IdRol
         WHERE c.Estado = 'PendienteAprobacion' AND r.Nombre = N'IngenieroForestal') AS IngenierosPorAprobar,
        (SELECT COUNT(*) FROM dbo.Propiedad WHERE Estado = 'PendienteEvaluacion' AND FechaDesactivacion IS NULL) AS FincasPorEvaluar,
        (SELECT COUNT(*) FROM dbo.AsignacionVisita WHERE Estado IN ('PendienteAceptacion','Aceptada','EnVisita')) AS VisitasEnCurso,
        (SELECT COUNT(*) FROM dbo.Propiedad WHERE Estado = 'Aprobada' AND FechaDesactivacion IS NULL) AS PlanesPorActivar,
        (SELECT COUNT(*) FROM dbo.Propiedad WHERE Estado = 'Activa' AND FechaDesactivacion IS NULL) AS FincasActivas,
        (SELECT ISNULL(SUM(MontoNeto), 0) FROM dbo.PagoSimulado WHERE Periodo = @Periodo) AS MontoMes;
END;
GO

CREATE OR ALTER PROCEDURE dbo.SP_OBTENER_PANEL_INGENIERO
    @IdCuentaAcceso INT
AS
BEGIN
    SET NOCOUNT ON;
    EXEC dbo.SP_VERIFICAR_CUENTA_ROL @IdCuentaAcceso, N'IngenieroForestal';

    DECLARE @Hoy DATE = CONVERT(DATE, DATEADD(HOUR, -6, SYSUTCDATETIME()));
    DECLARE @InicioMesUtc DATETIME2(3) = DATEADD(HOUR, 6, CONVERT(DATETIME2(3), DATEFROMPARTS(YEAR(@Hoy), MONTH(@Hoy), 1)));

    SELECT
        (SELECT COUNT(*) FROM dbo.Propiedad WHERE Estado = 'PendienteEvaluacion' AND FechaDesactivacion IS NULL) AS FincasEnCola,
        (SELECT COUNT(*) FROM dbo.AsignacionVisita WHERE IdCuentaIngeniero = @IdCuentaAcceso AND Estado = 'PendienteAceptacion') AS PorAceptar,
        (SELECT COUNT(*) FROM dbo.AsignacionVisita WHERE IdCuentaIngeniero = @IdCuentaAcceso
            AND Estado IN ('PendienteAceptacion','Aceptada')) AS VisitasAsignadas,
        (SELECT COUNT(*) FROM dbo.AsignacionVisita WHERE IdCuentaIngeniero = @IdCuentaAcceso AND Estado = 'EnVisita') AS EvaluacionesEnCurso,
        (SELECT COUNT(*) FROM dbo.VersionTecnica AS v JOIN dbo.AsignacionVisita AS a ON a.Id = v.IdAsignacion
         WHERE a.IdCuentaIngeniero = @IdCuentaAcceso AND v.Resultado IS NOT NULL
           AND v.FechaEvaluacion >= @InicioMesUtc) AS EvaluadasMes;
END;
GO

CREATE OR ALTER PROCEDURE dbo.SP_OBTENER_PANEL_DUENO
    @IdCuentaAcceso INT
AS
BEGIN
    SET NOCOUNT ON;
    EXEC dbo.SP_VERIFICAR_CUENTA_ROL @IdCuentaAcceso, N'Propietario';

    DECLARE @Hoy DATE = CONVERT(DATE, DATEADD(HOUR, -6, SYSUTCDATETIME()));
    DECLARE @Periodo DATE = DATEFROMPARTS(YEAR(@Hoy), MONTH(@Hoy), 1);

    SELECT
        (SELECT COUNT(*) FROM dbo.Propiedad WHERE IdCuentaDueno = @IdCuentaAcceso) AS FincasRegistradas,
        (SELECT COUNT(*) FROM dbo.Propiedad WHERE IdCuentaDueno = @IdCuentaAcceso
            AND Estado IN ('PendienteEvaluacion','Asignada','EnEvaluacion')) AS PendientesEvaluacion,
        (SELECT COUNT(*) FROM dbo.Propiedad WHERE IdCuentaDueno = @IdCuentaAcceso AND Estado = 'Activa') AS FincasActivas,
        (SELECT ISNULL(SUM(pago.MontoNeto), 0) FROM dbo.PagoSimulado AS pago
         JOIN dbo.PlanPago AS pl ON pl.Id = pago.IdPlan
         JOIN dbo.Propiedad AS p ON p.Id = pl.IdPropiedad
         WHERE p.IdCuentaDueno = @IdCuentaAcceso AND pago.Periodo = @Periodo) AS PagoMes;
END;
GO
