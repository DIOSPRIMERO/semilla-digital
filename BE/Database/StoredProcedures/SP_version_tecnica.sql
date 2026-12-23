SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- Permitir una version tecnica antes de resolver la evaluacion.
-- No modifica los resultados ni los datos tecnicos existentes.
SET XACT_ABORT ON;
BEGIN TRY
    BEGIN TRANSACTION;

    IF NOT EXISTS (
        SELECT 1 FROM sys.columns
        WHERE object_id = OBJECT_ID(N'dbo.VersionTecnica')
          AND name = N'Resultado'
          AND TYPE_NAME(user_type_id) = N'varchar'
          AND max_length = 15
    )
        THROW 53720, 'Se esperaba VersionTecnica.Resultado varchar(15).', 1;

    IF EXISTS (
        SELECT 1 FROM sys.columns
        WHERE object_id = OBJECT_ID(N'dbo.VersionTecnica')
          AND name = N'Resultado' AND is_nullable = 0
    )
        ALTER TABLE dbo.VersionTecnica ALTER COLUMN Resultado VARCHAR(15) NULL;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO

-- Campo compartido con el contrato de resolucion del PR45.
IF COL_LENGTH(N'dbo.VersionTecnica', N'HectareasValidadas') IS NULL
    ALTER TABLE dbo.VersionTecnica ADD HectareasValidadas DECIMAL(12,4) NULL;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID(N'dbo.VersionTecnica')
      AND name = N'HectareasValidadas'
      AND TYPE_NAME(user_type_id) = N'decimal' AND precision = 12 AND scale = 4
)
    THROW 53720, 'Se esperaba VersionTecnica.HectareasValidadas decimal(12,4).', 1;

IF NOT EXISTS (
    SELECT 1 FROM sys.check_constraints
    WHERE parent_object_id = OBJECT_ID(N'dbo.VersionTecnica')
      AND name = N'CK_VersionTecnica_Hectareas'
)
    ALTER TABLE dbo.VersionTecnica WITH CHECK ADD CONSTRAINT CK_VersionTecnica_Hectareas
        CHECK (HectareasValidadas IS NULL OR HectareasValidadas > 0);
GO

CREATE OR ALTER PROCEDURE dbo.SP_GUARDAR_VERSION_TECNICA
    @IdCuentaIngeniero INT,
    @IdAsignacion INT,
    @PendienteValidada NVARCHAR(MAX) = NULL,
    @TieneRiosQuebradasValidado BIT = NULL,
    @CantidadNacientesValidada INT = NULL,
    @TipoVegetacionValidada NVARCHAR(MAX) = NULL,
    @VegetacionOtraValidada NVARCHAR(MAX) = NULL,
    @UsoSueloValidado NVARCHAR(MAX) = NULL,
    @Observaciones NVARCHAR(MAX) = NULL,
    @HectareasValidadas DECIMAL(38,18) = NULL,
    @DevolverResultado BIT = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Inicial INT = @@TRANCOUNT,
        @Propiedad INT, @Declaracion INT, @Ingeniero INT,
        @Estado VARCHAR(30), @EstadoPropiedad VARCHAR(30),
        @Ahora DATETIME2(3), @Asignada DATETIME2(3),
        @Version INT, @ResultadoExistente VARCHAR(15),
        @Discrepancias BIT, @Anterior NVARCHAR(MAX), @Nuevo NVARCHAR(MAX),
        @Desactivacion DATETIME2(3), @VegetacionSolicitada NVARCHAR(MAX);

    BEGIN TRY
        IF @Inicial = 0 BEGIN TRANSACTION;
        ELSE SAVE TRANSACTION VersionTecnica87;

        IF @IdCuentaIngeniero IS NULL OR @IdCuentaIngeniero <= 0
           OR NOT EXISTS (
                SELECT 1
                FROM dbo.CuentaAcceso c WITH (HOLDLOCK)
                JOIN dbo.Rol r ON r.Id = c.IdRol
                WHERE c.Id = @IdCuentaIngeniero
                  AND c.Estado = 'Activa'
                  AND r.Nombre = N'IngenieroForestal'
           )
            THROW 53701, 'Se requiere una cuenta de ingeniero activa.', 1;

        SELECT @Propiedad = d.IdPropiedad
        FROM dbo.AsignacionVisita a
        JOIN dbo.DeclaracionDueno d ON d.Id = a.IdDeclaracion
        WHERE a.Id = @IdAsignacion;

        IF @Propiedad IS NULL
            THROW 53702, 'No existe la asignacion.', 1;

        -- Mismo orden de bloqueo: propiedad, asignacion y version tecnica.
        SELECT @EstadoPropiedad = Estado, @Desactivacion = FechaDesactivacion
        FROM dbo.Propiedad WITH (UPDLOCK, HOLDLOCK)
        WHERE Id = @Propiedad;

        SELECT @Declaracion = IdDeclaracion,
            @Ingeniero = IdCuentaIngeniero,
            @Estado = Estado,
            @Asignada = FechaAsignacion
        FROM dbo.AsignacionVisita WITH (UPDLOCK, HOLDLOCK)
        WHERE Id = @IdAsignacion;

        IF @Declaracion IS NULL
            THROW 53702, 'No existe la asignacion.', 1;

        IF @Ingeniero IS NULL OR @Ingeniero <> @IdCuentaIngeniero
            THROW 53703, 'La visita pertenece a otro ingeniero.', 1;

        SELECT @Version = Id, @ResultadoExistente = Resultado
        FROM dbo.VersionTecnica WITH (UPDLOCK, HOLDLOCK)
        WHERE IdAsignacion = @IdAsignacion;

        IF @ResultadoExistente IS NOT NULL
            THROW 53706, 'La evaluacion ya esta resuelta y no puede modificarse.', 1;

        IF @Estado IS NULL OR @Estado NOT IN ('Aceptada', 'EnVisita')
           OR @EstadoPropiedad IS NULL
           OR @EstadoPropiedad NOT IN ('Asignada', 'EnEvaluacion')
           OR @Desactivacion IS NOT NULL
            THROW 53704, 'La visita y la propiedad deben estar habilitadas para evaluacion.', 1;

        IF @Declaracion <> (
            SELECT TOP (1) Id
            FROM dbo.DeclaracionDueno WITH (HOLDLOCK)
            WHERE IdPropiedad = @Propiedad
            ORDER BY NumeroEnvio DESC, Id DESC
        )
            THROW 53705, 'La asignacion no corresponde a la ultima declaracion.', 1;

        SET @Ahora = SYSUTCDATETIME();
        IF @Asignada IS NULL OR @Asignada > @Ahora
            THROW 53704, 'La fecha de asignacion no es valida.', 1;

        SET @VegetacionSolicitada = @TipoVegetacionValidada;

        -- En una actualizacion, lo omitido conserva el dato tecnico existente.
        -- En el primer guardado, lo omitido toma el dato declarado por el dueno.
        SELECT
            @HectareasValidadas = COALESCE(@HectareasValidadas, v.HectareasValidadas, d.Hectareas),
            @PendienteValidada = LTRIM(RTRIM(COALESCE(
                @PendienteValidada, v.PendienteValidada, d.PendienteDeclarada))),
            @TieneRiosQuebradasValidado = COALESCE(
                @TieneRiosQuebradasValidado, v.TieneRiosQuebradasValidado, d.TieneRiosQuebradas),
            @CantidadNacientesValidada = COALESCE(
                @CantidadNacientesValidada, v.CantidadNacientesValidada, d.CantidadNacientes),
            @TipoVegetacionValidada = LTRIM(RTRIM(COALESCE(
                @TipoVegetacionValidada, v.TipoVegetacionValidada, d.TipoVegetacion))),
            @VegetacionOtraValidada = NULLIF(LTRIM(RTRIM(COALESCE(
                @VegetacionOtraValidada,
                CASE
                    WHEN @VegetacionSolicitada IS NOT NULL
                         AND LTRIM(RTRIM(@VegetacionSolicitada)) <> COALESCE(v.TipoVegetacionValidada, d.TipoVegetacion)
                        THEN NULL
                    WHEN v.Id IS NOT NULL THEN v.VegetacionOtraValidada
                    ELSE d.VegetacionOtra
                END))), N''),
            @UsoSueloValidado = LTRIM(RTRIM(COALESCE(
                @UsoSueloValidado, v.UsoSueloValidado, d.UsoSuelo))),
            @Observaciones = COALESCE(@Observaciones, v.Observaciones)
        FROM dbo.DeclaracionDueno d WITH (HOLDLOCK)
        LEFT JOIN dbo.VersionTecnica v ON v.Id = @Version
        WHERE d.Id = @Declaracion;

        SET @Observaciones = NULLIF(LTRIM(RTRIM(@Observaciones)), N'');

        IF @HectareasValidadas IS NULL OR @HectareasValidadas <= 0
           OR TRY_CONVERT(DECIMAL(12,4), @HectareasValidadas) IS NULL
           OR @HectareasValidadas <> TRY_CONVERT(DECIMAL(12,4), @HectareasValidadas)
           OR @PendienteValidada IS NULL
           OR @PendienteValidada COLLATE Latin1_General_100_BIN2 NOT IN (N'Plana', N'Inclinada', N'MuyInclinada')
           OR DATALENGTH(@PendienteValidada) > 60
           OR @TipoVegetacionValidada IS NULL
           OR @TipoVegetacionValidada COLLATE Latin1_General_100_BIN2 NOT IN (N'BosquePrimario', N'BosqueSecundario', N'Plantacion', N'Otra')
           OR DATALENGTH(@TipoVegetacionValidada) > 80
           OR @TieneRiosQuebradasValidado IS NULL
           OR @CantidadNacientesValidada IS NULL OR @CantidadNacientesValidada < 0
           OR NULLIF(@UsoSueloValidado, N'') IS NULL
           OR DATALENGTH(@UsoSueloValidado) > 200
           OR DATALENGTH(@VegetacionOtraValidada) > 400
           OR (@TipoVegetacionValidada = N'Otra' AND @VegetacionOtraValidada IS NULL)
           OR DATALENGTH(@Observaciones) > 4000
            THROW 53707, 'Revise los datos tecnicos y la descripcion de la vegetacion Otra.', 1;

        IF @TipoVegetacionValidada <> N'Otra'
            SET @VegetacionOtraValidada = NULL;

        SELECT @Discrepancias = CASE
            WHEN Hectareas <> @HectareasValidadas
              OR PendienteDeclarada <> @PendienteValidada
              OR TieneRiosQuebradas <> @TieneRiosQuebradasValidado
              OR CantidadNacientes <> @CantidadNacientesValidada
              OR TipoVegetacion <> @TipoVegetacionValidada
              OR ISNULL(VegetacionOtra, N'') <> ISNULL(@VegetacionOtraValidada, N'')
              OR UsoSuelo <> @UsoSueloValidado THEN 1 ELSE 0 END
        FROM dbo.DeclaracionDueno
        WHERE Id = @Declaracion;

        IF @Version IS NOT NULL
        BEGIN
            SELECT @Anterior = (
                SELECT * FROM dbo.VersionTecnica WHERE Id = @Version
                FOR JSON PATH, INCLUDE_NULL_VALUES, WITHOUT_ARRAY_WRAPPER
            );

            UPDATE dbo.VersionTecnica
            SET HectareasValidadas = @HectareasValidadas,
                PendienteValidada = @PendienteValidada,
                TieneRiosQuebradasValidado = @TieneRiosQuebradasValidado,
                CantidadNacientesValidada = @CantidadNacientesValidada,
                TipoVegetacionValidada = @TipoVegetacionValidada,
                VegetacionOtraValidada = @VegetacionOtraValidada,
                UsoSueloValidado = @UsoSueloValidado,
                TieneDiscrepancias = @Discrepancias,
                Observaciones = @Observaciones,
                FechaEvaluacion = @Ahora
            WHERE Id = @Version AND Resultado IS NULL;

            IF @@ROWCOUNT <> 1
                THROW 53706, 'La evaluacion ya esta resuelta y no puede modificarse.', 1;
        END
        ELSE
        BEGIN
            INSERT dbo.VersionTecnica (
                IdAsignacion, HectareasValidadas, PendienteValidada, TieneRiosQuebradasValidado,
                CantidadNacientesValidada, TipoVegetacionValidada,
                VegetacionOtraValidada, UsoSueloValidado, TieneDiscrepancias,
                Observaciones, Resultado, MotivoRechazo, FechaEvaluacion
            )
            VALUES (
                @IdAsignacion, @HectareasValidadas, @PendienteValidada, @TieneRiosQuebradasValidado,
                @CantidadNacientesValidada, @TipoVegetacionValidada,
                @VegetacionOtraValidada, @UsoSueloValidado, @Discrepancias,
                @Observaciones, NULL, NULL, @Ahora
            );
            SET @Version = CONVERT(INT, SCOPE_IDENTITY());
        END;

        -- Solo se escribe la version tecnica y su auditoria.
        -- No se actualizan DeclaracionDueno, AsignacionVisita ni Propiedad.
        SELECT @Nuevo = (
            SELECT v.*, @Declaracion AS IdDeclaracion, @Propiedad AS IdPropiedad
            FROM dbo.VersionTecnica v WHERE v.Id = @Version
            FOR JSON PATH, INCLUDE_NULL_VALUES, WITHOUT_ARRAY_WRAPPER
        );

        INSERT dbo.RegistroAuditoria (
            IdCuentaAcceso, Accion, TipoEntidadAfectada,
            IdentificadorAfectado, ValorAnterior, ValorNuevo
        )
        VALUES (
            @IdCuentaIngeniero, N'GuardarVersionTecnica', N'VersionTecnica',
            @Version, @Anterior, @Nuevo
        );

        IF @Inicial = 0 COMMIT TRANSACTION;

        IF @DevolverResultado = 1
            SELECT v.*, @Declaracion AS IdDeclaracion, @Propiedad AS IdPropiedad
            FROM dbo.VersionTecnica v WHERE v.Id = @Version;
    END TRY
    BEGIN CATCH
        IF @Inicial = 0 AND XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        ELSE IF @Inicial > 0 AND XACT_STATE() = 1 ROLLBACK TRANSACTION VersionTecnica87;
        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE dbo.SP_OBTENER_VERSIONES_TECNICAS
    @IdCuentaAcceso INT,
    @IdPropiedad INT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Rol NVARCHAR(100);
    SELECT @Rol = r.Nombre
    FROM dbo.CuentaAcceso c
    JOIN dbo.Rol r ON r.Id = c.IdRol
    WHERE c.Id = @IdCuentaAcceso AND c.Estado = 'Activa';

    IF @Rol IS NULL OR @Rol NOT IN (N'Administrador', N'IngenieroForestal')
        THROW 53701, 'Se requiere un administrador o ingeniero activo.', 1;

    IF NOT EXISTS (SELECT 1 FROM dbo.Propiedad WHERE Id = @IdPropiedad)
        THROW 53702, 'No existe la propiedad.', 1;

    IF @Rol = N'IngenieroForestal' AND NOT EXISTS (
        SELECT 1 FROM dbo.AsignacionVisita a
        JOIN dbo.DeclaracionDueno d ON d.Id = a.IdDeclaracion
        WHERE d.IdPropiedad = @IdPropiedad AND a.IdCuentaIngeniero = @IdCuentaAcceso
    )
        THROW 53703, 'La propiedad no tiene visitas asignadas a esta cuenta.', 1;

    SELECT v.*, d.Id AS IdDeclaracion, d.IdPropiedad
    FROM dbo.VersionTecnica v
    JOIN dbo.AsignacionVisita a ON a.Id = v.IdAsignacion
    JOIN dbo.DeclaracionDueno d ON d.Id = a.IdDeclaracion
    WHERE d.IdPropiedad = @IdPropiedad
      AND (@Rol = N'Administrador' OR a.IdCuentaIngeniero = @IdCuentaAcceso)
    ORDER BY v.FechaEvaluacion DESC, v.Id DESC;
END;
GO
