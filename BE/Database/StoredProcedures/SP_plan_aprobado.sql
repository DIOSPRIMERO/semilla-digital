SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF COL_LENGTH('dbo.PlanPago', 'IdVersionTecnicaOrigen') IS NULL
BEGIN
    ALTER TABLE dbo.PlanPago ADD IdVersionTecnicaOrigen INT NULL
        CONSTRAINT FK_PlanPago_CalculoAprobacion REFERENCES dbo.CalculoAprobacion(IdVersionTecnica);
END;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.PlanPago')
               AND name = 'UX_PlanPago_Aprobacion')
    CREATE UNIQUE INDEX UX_PlanPago_Aprobacion ON dbo.PlanPago(IdVersionTecnicaOrigen)
        WHERE IdVersionTecnicaOrigen IS NOT NULL;
GO

CREATE OR ALTER PROCEDURE dbo.SP_PREPARAR_PLAN_APROBADO
    @IdPropiedad INT,
    @IdVersionTecnica INT,
    @AhoraUtc DATETIME2(3),
    @IdPlan INT OUTPUT,
    @Creado BIT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    IF @@TRANCOUNT = 0 OR XACT_STATE() <> 1
        THROW 53800, 'El plan requiere una transaccion activa.', 1;

    SET @IdPlan = NULL;
    SET @Creado = 0;
    DECLARE @Estado VARCHAR(30), @VersionActual INT, @Resultado VARCHAR(15), @EstadoVisita VARCHAR(30),
            @Decision DATETIME2(3), @Configuracion INT, @Area DECIMAL(12,4),
            @AreaEvaluada DECIMAL(12,4), @Json NVARCHAR(MAX);
    SELECT @Estado = Estado FROM dbo.Propiedad WITH (UPDLOCK,HOLDLOCK) WHERE Id = @IdPropiedad;
    IF @Estado IS NULL OR @Estado NOT IN ('Aprobada', 'Activa')
        THROW 53801, 'La finca no tiene una aprobacion elegible.', 1;

    SELECT TOP (1) @VersionActual = v.Id, @Resultado = v.Resultado, @Decision = v.FechaEvaluacion,
        @EstadoVisita = a.Estado, @AreaEvaluada = COALESCE(v.HectareasValidadas, d.Hectareas)
    FROM dbo.VersionTecnica v
    JOIN dbo.AsignacionVisita a ON a.Id = v.IdAsignacion
    JOIN dbo.DeclaracionDueno d ON d.Id = a.IdDeclaracion
    WHERE d.IdPropiedad = @IdPropiedad AND v.Resultado IN ('Aprobada','Rechazada')
    ORDER BY v.FechaEvaluacion DESC, v.Id DESC;

    IF @IdVersionTecnica IS NULL OR @VersionActual IS NULL OR @VersionActual <> @IdVersionTecnica OR @Resultado <> 'Aprobada'
        OR @EstadoVisita <> 'Completada' OR @AhoraUtc IS NULL OR @Decision > @AhoraUtc
        THROW 53801, 'La version indicada no es el dictamen aprobado actual de la finca.', 1;

    SELECT @Configuracion = IdConfiguracionPago, @Area = HectareasAplicadas, @Json = ResultadoJson
    FROM dbo.CalculoAprobacion WITH (HOLDLOCK) WHERE IdVersionTecnica = @IdVersionTecnica;
    IF @Json IS NULL
        THROW 53802, 'La aprobacion no tiene un calculo confirmado.', 1;

    IF NOT EXISTS (
        SELECT 1 FROM OPENJSON(@Json) WITH (
            Configuracion INT '$.IdConfiguracionPago', Area DECIMAL(12,4) '$.HectareasAplicadas',
            Tarifa DECIMAL(19,4) '$.TarifaAplicada', Base DECIMAL(19,2) '$.PagoBase',
            Bonos DECIMAL(19,2) '$.Bonificaciones.MontoReconocido',
            SinTope DECIMAL(19,2) '$.Bonificaciones.MontoSinTope',
            Reduccion DECIMAL(19,2) '$.Bonificaciones.MontoReduccionPorTope',
            Bruto DECIMAL(19,2) '$.Deducciones.MontoBruto',
            Plataforma DECIMAL(19,2) '$.Deducciones.MontoPlataforma',
            Ingeniero DECIMAL(19,2) '$.Deducciones.MontoIngeniero',
            Ajuste DECIMAL(19,2) '$.Deducciones.AjusteRedondeoIngeniero',
            Total DECIMAL(19,2) '$.Deducciones.MontoTotalDeducciones',
            Neto DECIMAL(19,2) '$.Deducciones.MontoNeto'
        ) datos
        WHERE Configuracion = @Configuracion AND Area = @Area AND @Area = @AreaEvaluada AND Tarifa > 0 AND Base >= 0
            AND Bonos >= 0 AND SinTope - Reduccion = Bonos AND Reduccion >= 0
            AND Base + Bonos = Bruto AND Plataforma >= 0 AND Ingeniero >= 0
            AND Plataforma + Ingeniero = Total AND Bruto - Total = Neto AND Neto >= 0
            AND Ajuste IS NOT NULL
    )
        THROW 53803, 'El calculo confirmado es incompleto o no concilia.', 1;

    DECLARE @PlanPropiedad INT, @PlanEstado VARCHAR(15);
    SELECT @IdPlan = Id, @PlanPropiedad = IdPropiedad, @PlanEstado = Estado
    FROM dbo.PlanPago WITH (UPDLOCK,HOLDLOCK) WHERE IdVersionTecnicaOrigen = @IdVersionTecnica;
    IF @IdPlan IS NOT NULL
    BEGIN
        IF @Estado = 'Activa' AND @PlanPropiedad = @IdPropiedad AND @PlanEstado = 'Activo'
            RETURN;
        THROW 53804, 'Existe un plan previo incompatible con esta aprobacion.', 1;
    END;

    IF @Estado <> 'Aprobada' OR EXISTS (
        SELECT 1 FROM dbo.PlanPago WITH (UPDLOCK,HOLDLOCK)
        WHERE IdPropiedad = @IdPropiedad AND Estado = 'Activo'
    ) OR EXISTS (SELECT 1 FROM dbo.PagoSimulado WHERE IdVersionTecnica = @IdVersionTecnica)
        THROW 53804, 'Existe un estado o plan previo incompatible con esta aprobacion.', 1;

    DECLARE @Activacion DATE = CONVERT(DATE, DATEADD(HOUR,-6,@AhoraUtc));
    INSERT dbo.PlanPago (IdPropiedad, IdVersionTecnicaOrigen, FechaGeneracion, FechaActivacion, PrimerPeriodo)
    VALUES (@IdPropiedad, @IdVersionTecnica, @AhoraUtc, @Activacion, DATEADD(DAY,1,EOMONTH(@Activacion)));
    SET @IdPlan = CONVERT(INT,SCOPE_IDENTITY());
    SET @Creado = 1;
END;
GO

CREATE OR ALTER PROCEDURE dbo.SP_OBTENER_HISTORIAL_PLAN_PAGO
    @IdCuentaAcceso INT,
    @IdPropiedad INT,
    @Desde DATE = NULL,
    @Hasta DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF (@Desde IS NOT NULL AND DAY(@Desde) <> 1) OR (@Hasta IS NOT NULL AND DAY(@Hasta) <> 1)
        OR @Desde > @Hasta
        THROW 53805, 'Indique un rango valido de periodos mensuales.', 1;

    DECLARE @Rol NVARCHAR(100), @Dueno INT;
    SELECT @Rol = r.Nombre FROM dbo.CuentaAcceso c JOIN dbo.Rol r ON r.Id = c.IdRol
    WHERE c.Id = @IdCuentaAcceso AND c.Estado = 'Activa';
    SELECT @Dueno = IdCuentaDueno FROM dbo.Propiedad WHERE Id = @IdPropiedad;
    IF @Dueno IS NULL OR @Rol IS NULL OR (@Rol <> N'Administrador'
        AND (@Rol <> N'Propietario' OR @Dueno <> @IdCuentaAcceso))
        THROW 53806, 'No tiene acceso al historial de la finca.', 1;

    SELECT historial.IdPlan, historial.IdPago, historial.Periodo, historial.Tipo,
           historial.IdVersionTecnica, historial.IdConfiguracion, historial.CalculoJson
    FROM (
        SELECT p.Id AS IdPlan, CONVERT(INT,NULL) AS IdPago, p.PrimerPeriodo AS Periodo,
               'Proyeccion' AS Tipo, c.IdVersionTecnica, c.IdConfiguracionPago AS IdConfiguracion,
               c.ResultadoJson AS CalculoJson
        FROM dbo.PlanPago p JOIN dbo.CalculoAprobacion c ON c.IdVersionTecnica = p.IdVersionTecnicaOrigen
        WHERE p.IdPropiedad = @IdPropiedad
          AND NOT EXISTS (SELECT 1 FROM dbo.PagoSimulado pago WHERE pago.IdPlan = p.Id AND pago.Periodo = p.PrimerPeriodo)
        UNION ALL
        SELECT p.Id, pago.Id, pago.Periodo, 'PagoRegistrado', pago.IdVersionTecnica, pago.IdConfiguracion,
               (SELECT pago.*, JSON_QUERY((SELECT detalle.* FROM dbo.DetallePago detalle
                    WHERE detalle.IdPago = pago.Id ORDER BY detalle.Id FOR JSON PATH)) AS Detalle
                FOR JSON PATH, WITHOUT_ARRAY_WRAPPER)
        FROM dbo.PlanPago p JOIN dbo.PagoSimulado pago ON pago.IdPlan = p.Id
        WHERE p.IdPropiedad = @IdPropiedad
    ) historial
    WHERE (@Desde IS NULL OR historial.Periodo >= @Desde)
        AND (@Hasta IS NULL OR historial.Periodo <= @Hasta)
    ORDER BY historial.Periodo DESC, historial.IdPlan DESC, historial.IdPago DESC;
END;
GO
