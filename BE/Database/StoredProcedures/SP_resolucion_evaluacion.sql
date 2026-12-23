-- Integracion con el contrato del PR45 (tareas 91/92).
-- Ejecutar despues de SP_version_tecnica.sql.
-- Resuelve la MISMA VersionTecnica; no inserta otra fila ni cambia las evidencias.
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'dbo.CalculoAprobacion', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CalculoAprobacion (
        IdVersionTecnica INT NOT NULL CONSTRAINT PK_CalculoAprobacion PRIMARY KEY
            REFERENCES dbo.VersionTecnica(Id),
        IdConfiguracionPago INT NOT NULL REFERENCES dbo.ConfiguracionPago(Id),
        HectareasAplicadas DECIMAL(12,4) NOT NULL CHECK (HectareasAplicadas > 0),
        ResultadoJson NVARCHAR(MAX) NOT NULL CHECK (ISJSON(ResultadoJson) = 1)
    );
END;
GO

CREATE OR ALTER PROCEDURE dbo.SP_REGISTRAR_RESOLUCION_EVALUACION
    @IdAsignacion INT,
    @IdCuentaIngeniero INT,
    @Resultado NVARCHAR(MAX),
    @HectareasValidadas DECIMAL(38,18) = NULL,
    @PendienteValidada NVARCHAR(MAX) = NULL,
    @TieneRiosQuebradasValidado BIT = NULL,
    @CantidadNacientesValidada INT = NULL,
    @TipoVegetacionValidada NVARCHAR(MAX) = NULL,
    @VegetacionOtraValidada NVARCHAR(MAX) = NULL,
    @UsoSueloValidado NVARCHAR(MAX) = NULL,
    @Observaciones NVARCHAR(MAX) = NULL,
    @MotivoRechazo NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Inicial INT = @@TRANCOUNT, @Propiedad INT, @Declaracion INT,
        @Ingeniero INT, @Version INT, @ResultadoAnterior VARCHAR(15),
        @EstadoPropiedad VARCHAR(30), @EstadoVisita VARCHAR(30),
        @Antes NVARCHAR(MAX), @Despues NVARCHAR(MAX), @Ahora DATETIME2(3), @FechaBorrador DATETIME2(3),
        @IdConfiguracionPago INT, @ConfiguracionesVigentes INT;

    BEGIN TRY
        IF @Inicial = 0 BEGIN TRANSACTION;
        ELSE SAVE TRANSACTION ResolverVersion87;

        IF NOT EXISTS (
            SELECT 1 FROM dbo.CuentaAcceso c WITH (HOLDLOCK)
            JOIN dbo.Rol r ON r.Id = c.IdRol
            WHERE c.Id = @IdCuentaIngeniero AND c.Estado = 'Activa'
              AND r.Nombre = N'IngenieroForestal'
        )
            THROW 53701, 'Se requiere una cuenta de ingeniero activa.', 1;

        SELECT @Propiedad = d.IdPropiedad
        FROM dbo.AsignacionVisita a
        JOIN dbo.DeclaracionDueno d ON d.Id = a.IdDeclaracion
        WHERE a.Id = @IdAsignacion;
        IF @Propiedad IS NULL
            THROW 51801, 'La visita no existe.', 1;

        -- Mismo orden de bloqueo que el guardado tecnico: propiedad, asignacion, version.
        SELECT @EstadoPropiedad = Estado
        FROM dbo.Propiedad WITH (UPDLOCK, HOLDLOCK)
        WHERE Id = @Propiedad;

        SELECT @Declaracion = IdDeclaracion, @Ingeniero = IdCuentaIngeniero,
            @EstadoVisita = Estado
        FROM dbo.AsignacionVisita WITH (UPDLOCK, HOLDLOCK)
        WHERE Id = @IdAsignacion;
        IF @Declaracion IS NULL
            THROW 51801, 'La visita no existe.', 1;
        IF @Ingeniero IS NULL OR @Ingeniero <> @IdCuentaIngeniero
            THROW 51802, 'Esta visita esta asignada a otro ingeniero.', 1;

        SELECT @Version = Id, @ResultadoAnterior = Resultado, @FechaBorrador = FechaEvaluacion
        FROM dbo.VersionTecnica WITH (UPDLOCK, HOLDLOCK)
        WHERE IdAsignacion = @IdAsignacion;
        IF @Version IS NULL
            THROW 51807, 'Guarde primero la version tecnica antes de resolver la visita.', 1;
        SET @Resultado = LTRIM(RTRIM(@Resultado));
        IF @ResultadoAnterior IS NOT NULL
        BEGIN
            IF @ResultadoAnterior = 'Aprobada' AND @Resultado COLLATE Latin1_General_100_BIN2 = N'Aprobada'
               AND EXISTS (SELECT 1 FROM dbo.CalculoAprobacion WHERE IdVersionTecnica = @Version)
               AND NOT EXISTS (
                    SELECT 1 FROM dbo.VersionTecnica v WHERE v.Id = @Version AND (
                        @HectareasValidadas IS NOT NULL AND (@HectareasValidadas <> v.HectareasValidadas OR v.HectareasValidadas IS NULL)
                        OR @PendienteValidada IS NOT NULL AND @PendienteValidada COLLATE Latin1_General_100_BIN2 <> v.PendienteValidada
                        OR @TieneRiosQuebradasValidado IS NOT NULL AND @TieneRiosQuebradasValidado <> v.TieneRiosQuebradasValidado
                        OR @CantidadNacientesValidada IS NOT NULL AND @CantidadNacientesValidada <> v.CantidadNacientesValidada
                        OR @TipoVegetacionValidada IS NOT NULL AND @TipoVegetacionValidada COLLATE Latin1_General_100_BIN2 <> v.TipoVegetacionValidada
                        OR @VegetacionOtraValidada IS NOT NULL AND
                            (@VegetacionOtraValidada COLLATE Latin1_General_100_BIN2 <> v.VegetacionOtraValidada OR v.VegetacionOtraValidada IS NULL)
                        OR @UsoSueloValidado IS NOT NULL AND @UsoSueloValidado COLLATE Latin1_General_100_BIN2 <> v.UsoSueloValidado
                        OR @Observaciones IS NOT NULL AND
                            (@Observaciones COLLATE Latin1_General_100_BIN2 <> v.Observaciones OR v.Observaciones IS NULL)
                    )
               )
            BEGIN
                EXEC dbo.SP_OBTENER_RESOLUCION_EVALUACION
                    @IdAsignacion = @IdAsignacion, @IdCuentaAcceso = @IdCuentaIngeniero;
                IF @Inicial = 0 COMMIT TRANSACTION;
                RETURN;
            END;
            THROW 51804, 'La evaluacion ya tiene una decision definitiva.', 1;
        END;

        SET @MotivoRechazo = NULLIF(LTRIM(RTRIM(@MotivoRechazo)), N'');
        IF @Resultado IS NULL
           OR @Resultado COLLATE Latin1_General_100_BIN2 NOT IN (N'Aprobada', N'Rechazada')
           OR DATALENGTH(@Resultado) > 30
            THROW 51805, 'La decision debe ser Aprobada o Rechazada.', 1;
        IF @Resultado = N'Aprobada' AND @Inicial = 0
            THROW 51803, 'La aprobacion requiere la transaccion del calculo.', 1;
        IF @Resultado = N'Aprobada' SET @MotivoRechazo = NULL;
        IF (@Resultado = N'Rechazada' AND @MotivoRechazo IS NULL)
           OR DATALENGTH(@MotivoRechazo) > 2000
            THROW 51806, 'Ingrese un motivo de rechazo de hasta 1000 caracteres.', 1;

        SELECT @Antes = (
            SELECT v.*, @EstadoVisita AS EstadoVisita, @EstadoPropiedad AS EstadoPropiedad
            FROM dbo.VersionTecnica v WHERE v.Id = @Version
            FOR JSON PATH, INCLUDE_NULL_VALUES, WITHOUT_ARRAY_WRAPPER
        );

        -- Reutilizar validaciones, discrepancias y persistencia del formulario.
        -- Suprimir solo el result set interno; la resolucion devuelve una sola fila al API.
        EXEC dbo.SP_GUARDAR_VERSION_TECNICA
            @IdCuentaIngeniero = @IdCuentaIngeniero,
            @IdAsignacion = @IdAsignacion,
            @HectareasValidadas = @HectareasValidadas,
            @PendienteValidada = @PendienteValidada,
            @TieneRiosQuebradasValidado = @TieneRiosQuebradasValidado,
            @CantidadNacientesValidada = @CantidadNacientesValidada,
            @TipoVegetacionValidada = @TipoVegetacionValidada,
            @VegetacionOtraValidada = @VegetacionOtraValidada,
            @UsoSueloValidado = @UsoSueloValidado,
            @Observaciones = @Observaciones,
            @DevolverResultado = 0;

        SET @Ahora = SYSUTCDATETIME();
        UPDATE dbo.VersionTecnica
        SET Resultado = @Resultado, MotivoRechazo = @MotivoRechazo,
            FechaEvaluacion = @Ahora
        WHERE Id = @Version AND Resultado IS NULL;
        IF @@ROWCOUNT <> 1
            THROW 51804, 'La evaluacion ya tiene una decision definitiva.', 1;

        UPDATE dbo.AsignacionVisita
        SET Estado = 'Completada', FechaVisitaReal = COALESCE(FechaVisitaReal, @Ahora)
        WHERE Id = @IdAsignacion;
        UPDATE dbo.Propiedad SET Estado = @Resultado WHERE Id = @Propiedad;

        IF @Resultado = N'Aprobada'
        BEGIN
            -- Fijar la referencia antes de escribir la bitacora inmutable.
            -- HOLDLOCK conserva esta seleccion para el calculo de la misma transaccion.
            SELECT @ConfiguracionesVigentes = COUNT(*), @IdConfiguracionPago = MIN(Id)
            FROM dbo.ConfiguracionPago WITH (HOLDLOCK)
            WHERE VigenciaDesde <= @Ahora AND (VigenciaHasta IS NULL OR @Ahora < VigenciaHasta);
            IF @ConfiguracionesVigentes = 0 THROW 51830, 'No hay configuracion vigente.', 1;
            IF @ConfiguracionesVigentes > 1 THROW 51831, 'Hay mas de una configuracion vigente.', 1;
        END;

        SELECT @Despues = (
            SELECT v.*, N'Completada' AS EstadoVisita, @Resultado AS EstadoPropiedad,
                @IdConfiguracionPago AS IdConfiguracionPago
            FROM dbo.VersionTecnica v WHERE v.Id = @Version
            FOR JSON PATH, INCLUDE_NULL_VALUES, WITHOUT_ARRAY_WRAPPER
        );
        INSERT dbo.RegistroAuditoria (
            IdCuentaAcceso, Accion, TipoEntidadAfectada,
            IdentificadorAfectado, ValorAnterior, ValorNuevo, FechaHora
        )
        VALUES (
            @IdCuentaIngeniero, N'RegistrarResolucionEvaluacion', N'VersionTecnica',
            @Version, @Antes, @Despues, @Ahora
        );

        IF @Inicial = 0 COMMIT TRANSACTION;
        SELECT v.*, @Declaracion AS IdDeclaracion, @Propiedad AS IdPropiedad,
            @Resultado AS EstadoPropiedad,
            @IdCuentaIngeniero AS IdCuentaResponsable, @FechaBorrador AS FechaBorrador, @Ahora AS FechaDecision
        FROM dbo.VersionTecnica v WHERE v.Id = @Version;
    END TRY
    BEGIN CATCH
        IF @Inicial = 0 AND XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        ELSE IF @Inicial > 0 AND XACT_STATE() = 1 ROLLBACK TRANSACTION ResolverVersion87;
        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE dbo.SP_OBTENER_RESOLUCION_EVALUACION
    @IdAsignacion INT,
    @IdCuentaAcceso INT
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Rol NVARCHAR(100), @Ingeniero INT;
    SELECT @Rol = r.Nombre
    FROM dbo.CuentaAcceso c JOIN dbo.Rol r ON r.Id = c.IdRol
    WHERE c.Id = @IdCuentaAcceso AND c.Estado = 'Activa';
    IF @Rol IS NULL OR @Rol NOT IN (N'Administrador', N'IngenieroForestal')
        THROW 53701, 'Se requiere un administrador o ingeniero activo.', 1;

    SELECT @Ingeniero = IdCuentaIngeniero FROM dbo.AsignacionVisita WHERE Id = @IdAsignacion;
    IF @Ingeniero IS NULL THROW 51801, 'La visita no existe.', 1;
    IF @Rol = N'IngenieroForestal' AND @Ingeniero <> @IdCuentaAcceso
        THROW 53703, 'La visita pertenece a otro ingeniero.', 1;

    SELECT v.*, d.Id AS IdDeclaracion, d.IdPropiedad, p.Estado AS EstadoPropiedad,
        dictamen.IdCuentaResponsable, dictamen.FechaBorrador, dictamen.FechaDecision, calculo.ResultadoJson AS CalculoJson
    FROM dbo.VersionTecnica v
    JOIN dbo.AsignacionVisita a ON a.Id = v.IdAsignacion
    JOIN dbo.DeclaracionDueno d ON d.Id = a.IdDeclaracion
    JOIN dbo.Propiedad p ON p.Id = d.IdPropiedad
    LEFT JOIN dbo.CalculoAprobacion calculo ON calculo.IdVersionTecnica = v.Id
    OUTER APPLY (
        SELECT
            CASE WHEN COUNT_BIG(*) = 1 THEN MAX(ra.IdCuentaAcceso) END AS IdCuentaResponsable,
            CASE WHEN COUNT_BIG(*) = 1 THEN MAX(TRY_CONVERT(DATETIME2(3), JSON_VALUE(
                CASE WHEN ISJSON(ra.ValorAnterior) = 1 THEN ra.ValorAnterior END, '$.FechaEvaluacion'), 126)) END AS FechaBorrador,
            CASE WHEN COUNT_BIG(*) = 1 THEN MAX(TRY_CONVERT(DATETIME2(3), JSON_VALUE(
                CASE WHEN ISJSON(ra.ValorNuevo) = 1 THEN ra.ValorNuevo END, '$.FechaEvaluacion'), 126)) END AS FechaDecision
        FROM dbo.RegistroAuditoria ra
        WHERE ra.TipoEntidadAfectada = N'VersionTecnica'
          AND ra.Accion = N'RegistrarResolucionEvaluacion'
          AND ra.IdentificadorAfectado = v.Id
    ) AS dictamen
    WHERE a.Id = @IdAsignacion AND v.Resultado IS NOT NULL;
END;
GO

CREATE OR ALTER PROCEDURE dbo.SP_OBTENER_ENTRADAS_CALCULO_APROBACION
    @IdVersionTecnica INT
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @FechaDecision DATETIME2(3), @Hectareas DECIMAL(12,4);
    SELECT @FechaDecision = v.FechaEvaluacion, @Hectareas = COALESCE(v.HectareasValidadas, d.Hectareas)
    FROM dbo.VersionTecnica v
    JOIN dbo.AsignacionVisita a ON a.Id = v.IdAsignacion
    JOIN dbo.DeclaracionDueno d ON d.Id = a.IdDeclaracion
    WHERE v.Id = @IdVersionTecnica AND v.Resultado = 'Aprobada';
    IF @FechaDecision IS NULL THROW 51803, 'Se requiere una evaluacion aprobada.', 1;

    DECLARE @Vigentes INT, @IdConfiguracion INT;
    SELECT @Vigentes = COUNT(*), @IdConfiguracion = MIN(Id)
    FROM dbo.ConfiguracionPago WITH (HOLDLOCK)
    WHERE VigenciaDesde <= @FechaDecision AND (VigenciaHasta IS NULL OR @FechaDecision < VigenciaHasta);
    IF @Vigentes = 0 THROW 51830, 'No hay configuracion vigente.', 1;
    IF @Vigentes > 1 THROW 51831, 'Hay mas de una configuracion vigente.', 1;

    SELECT c.*, @Hectareas AS HectareasAplicables FROM dbo.ConfiguracionPago c WHERE c.Id = @IdConfiguracion;
END;
GO

CREATE OR ALTER PROCEDURE dbo.SP_GUARDAR_CALCULO_APROBACION
    @IdVersionTecnica INT,
    @IdConfiguracionPago INT,
    @HectareasAplicadas DECIMAL(12,4),
    @ResultadoJson NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;
    IF @@TRANCOUNT = 0 OR NOT EXISTS (
        SELECT 1 FROM dbo.VersionTecnica WHERE Id = @IdVersionTecnica AND Resultado = 'Aprobada'
    )
        THROW 51803, 'El calculo requiere la transaccion de una aprobacion.', 1;

    INSERT dbo.CalculoAprobacion (IdVersionTecnica, IdConfiguracionPago, HectareasAplicadas, ResultadoJson)
    VALUES (@IdVersionTecnica, @IdConfiguracionPago, @HectareasAplicadas, @ResultadoJson);
END;
GO
