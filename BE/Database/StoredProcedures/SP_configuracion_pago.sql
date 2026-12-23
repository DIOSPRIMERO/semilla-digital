-- Instalar este archivo antes de SP_configuracion_deducciones.sql del mismo cambio.
CREATE OR ALTER PROCEDURE dbo.SP_VERIFICAR_ADMIN_CONFIGURACION_PAGO
    @IdCuentaAdministrador INT
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (
        SELECT 1
        FROM dbo.CuentaAcceso AS c WITH (HOLDLOCK)
        JOIN dbo.Rol AS r WITH (HOLDLOCK) ON r.Id = c.IdRol
        WHERE c.Id = @IdCuentaAdministrador
          AND c.Estado = 'Activa'
          AND r.Nombre = N'Administrador'
    )
        THROW 53012, 'Se requiere una cuenta de administrador activa.', 1;
END;

GO
CREATE OR ALTER PROCEDURE dbo.SP_VERSIONAR_CONFIGURACION_PAGO
    @IdCuentaAdministrador INT,
    @IdConfiguracionEsperada INT,
    @Accion NVARCHAR(100),
    @IdNuevo INT OUTPUT,
    @TarifaPorHectarea DECIMAL(19,4) = NULL,
    @BonificacionBosquePrimarioPct DECIMAL(7,4) = NULL,
    @BonificacionBosqueSecundarioPct DECIMAL(7,4) = NULL,
    @BonificacionPlantacionPct DECIMAL(7,4) = NULL,
    @BonificacionRiosQuebradasPct DECIMAL(7,4) = NULL,
    @BonificacionPorNacientePct DECIMAL(7,4) = NULL,
    @BonificacionPendienteInclinadaPct DECIMAL(7,4) = NULL,
    @BonificacionPendienteMuyInclinadaPct DECIMAL(7,4) = NULL,
    @TopeBonificacionPct DECIMAL(7,4) = NULL,
    @DeduccionPlataformaPct DECIMAL(7,4) = NULL,
    @DeduccionIngenieroPct DECIMAL(7,4) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    -- Los errores de negocio recuperables conservan la transaccion del llamador.
    -- Si SQL la revierte o la deja no confirmable, el llamador debe recuperarla completa.
    SET XACT_ABORT OFF;

    IF @IdConfiguracionEsperada IS NULL OR @IdConfiguracionEsperada <= 0
        THROW 53011, 'Indique la configuracion consultada previamente.', 1;

    DECLARE @TransaccionesIniciales INT = @@TRANCOUNT;
    DECLARE @Bloqueo INT, @IdActual INT, @DesdeActual DATETIME2(3),
            @Ahora DATETIME2(3), @Anterior NVARCHAR(MAX), @Nuevo NVARCHAR(MAX);

    BEGIN TRY
        IF @TransaccionesIniciales = 0 BEGIN TRANSACTION;
        ELSE SAVE TRANSACTION VersionarConfiguracion;

        EXEC dbo.SP_VERIFICAR_ADMIN_CONFIGURACION_PAGO @IdCuentaAdministrador;

        SELECT @Bloqueo = COUNT(*) FROM dbo.ConfiguracionPago WITH (UPDLOCK, HOLDLOCK);
        SELECT @IdActual = Id, @DesdeActual = VigenciaDesde
        FROM dbo.ConfiguracionPago
        WHERE VigenciaHasta IS NULL;

        IF @@ROWCOUNT <> 1
            THROW 53013, 'Debe existir una sola configuracion sin fecha de cierre.', 1;
        IF @IdActual <> @IdConfiguracionEsperada
            THROW 53014, 'La configuracion cambio. Consulte nuevamente antes de guardar.', 1;
        IF EXISTS (
            SELECT 1 FROM dbo.ConfiguracionPago
            WHERE Id <> @IdActual AND VigenciaHasta > @DesdeActual
        )
            THROW 53015, 'Revise las vigencias: existen versiones incompatibles.', 1;

        SET @Ahora = SYSUTCDATETIME();
        IF @Ahora <= @DesdeActual
            THROW 53016, 'La nueva vigencia debe ser posterior a la actual. Intente nuevamente.', 1;

        SELECT @Anterior = (SELECT * FROM dbo.ConfiguracionPago WHERE Id = @IdActual FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);

        UPDATE dbo.ConfiguracionPago SET VigenciaHasta = @Ahora WHERE Id = @IdActual;

        INSERT dbo.ConfiguracionPago (
            IdCuentaAdministrador, TarifaPorHectarea, BonificacionBosquePrimarioPct,
            BonificacionBosqueSecundarioPct, BonificacionPlantacionPct, BonificacionRiosQuebradasPct,
            BonificacionPorNacientePct, BonificacionPendienteInclinadaPct, BonificacionPendienteMuyInclinadaPct,
            TopeBonificacionPct, DeduccionPlataformaPct, DeduccionIngenieroPct, VigenciaDesde
        )
        SELECT @IdCuentaAdministrador,
               COALESCE(@TarifaPorHectarea, TarifaPorHectarea),
               COALESCE(@BonificacionBosquePrimarioPct, BonificacionBosquePrimarioPct),
               COALESCE(@BonificacionBosqueSecundarioPct, BonificacionBosqueSecundarioPct),
               COALESCE(@BonificacionPlantacionPct, BonificacionPlantacionPct),
               COALESCE(@BonificacionRiosQuebradasPct, BonificacionRiosQuebradasPct),
               COALESCE(@BonificacionPorNacientePct, BonificacionPorNacientePct),
               COALESCE(@BonificacionPendienteInclinadaPct, BonificacionPendienteInclinadaPct),
               COALESCE(@BonificacionPendienteMuyInclinadaPct, BonificacionPendienteMuyInclinadaPct),
               COALESCE(@TopeBonificacionPct, TopeBonificacionPct),
               COALESCE(@DeduccionPlataformaPct, DeduccionPlataformaPct),
               COALESCE(@DeduccionIngenieroPct, DeduccionIngenieroPct), @Ahora
        FROM dbo.ConfiguracionPago WHERE Id = @IdActual;

        SET @IdNuevo = CONVERT(INT, SCOPE_IDENTITY());
        SELECT @Nuevo = (SELECT * FROM dbo.ConfiguracionPago WHERE Id = @IdNuevo FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);

        INSERT dbo.RegistroAuditoria (IdCuentaAcceso, Accion, TipoEntidadAfectada, IdentificadorAfectado, ValorAnterior, ValorNuevo)
        VALUES (@IdCuentaAdministrador, @Accion, N'ConfiguracionPago', @IdNuevo, @Anterior, @Nuevo);

        IF @TransaccionesIniciales = 0 COMMIT TRANSACTION;

    END TRY
    BEGIN CATCH
        IF @TransaccionesIniciales = 0 AND XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        ELSE IF @TransaccionesIniciales > 0 AND XACT_STATE() = 1 ROLLBACK TRANSACTION VersionarConfiguracion;
        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE dbo.SP_OBTENER_CONFIGURACION_PAGO_VIGENTE
    @IdCuentaAdministrador INT
AS
BEGIN
    SET NOCOUNT ON;
    EXEC dbo.SP_VERIFICAR_ADMIN_CONFIGURACION_PAGO @IdCuentaAdministrador;

    DECLARE @Ahora DATETIME2(3) = SYSUTCDATETIME(), @Id INT;
    SELECT @Id = Id
    FROM dbo.ConfiguracionPago WITH (HOLDLOCK)
    WHERE VigenciaDesde <= @Ahora AND (VigenciaHasta IS NULL OR @Ahora < VigenciaHasta);

    IF @@ROWCOUNT <> 1
        THROW 53000, 'Debe existir exactamente una configuracion vigente.', 1;

    SELECT Id, IdCuentaAdministrador, TarifaPorHectarea, BonificacionBosquePrimarioPct, BonificacionBosqueSecundarioPct, BonificacionPlantacionPct, BonificacionRiosQuebradasPct, BonificacionPorNacientePct, BonificacionPendienteInclinadaPct, BonificacionPendienteMuyInclinadaPct, TopeBonificacionPct, DeduccionPlataformaPct, DeduccionIngenieroPct, VigenciaDesde, VigenciaHasta, FechaCreacion
    FROM dbo.ConfiguracionPago WHERE Id = @Id;
END;
GO

CREATE OR ALTER PROCEDURE dbo.SP_GUARDAR_TARIFA_POR_HECTAREA
    @IdCuentaAdministrador INT,
    @IdConfiguracionEsperada INT,
    @TarifaPorHectarea DECIMAL(38,23)
AS
BEGIN
    SET NOCOUNT ON;

    IF @TarifaPorHectarea IS NULL OR @TarifaPorHectarea <= 0
       OR @TarifaPorHectarea > 999999999999999.9999
       OR @TarifaPorHectarea <> ROUND(@TarifaPorHectarea, 4, 1)
        THROW 53010, 'La tarifa debe ser mayor que cero y caber en DECIMAL(19,4).', 1;

    DECLARE @ValorTarifaPorHectarea DECIMAL(19,4) = @TarifaPorHectarea;
    DECLARE @IdNuevo INT;
    EXEC dbo.SP_VERSIONAR_CONFIGURACION_PAGO @IdCuentaAdministrador, @IdConfiguracionEsperada,
         N'CambiarTarifaPorHectarea', @IdNuevo OUTPUT,
         @TarifaPorHectarea = @ValorTarifaPorHectarea;
    SELECT Id, IdCuentaAdministrador, TarifaPorHectarea, BonificacionBosquePrimarioPct, BonificacionBosqueSecundarioPct, BonificacionPlantacionPct, BonificacionRiosQuebradasPct, BonificacionPorNacientePct, BonificacionPendienteInclinadaPct, BonificacionPendienteMuyInclinadaPct, TopeBonificacionPct, DeduccionPlataformaPct, DeduccionIngenieroPct, VigenciaDesde, VigenciaHasta, FechaCreacion
    FROM dbo.ConfiguracionPago WHERE Id = @IdNuevo;
END;
GO

CREATE OR ALTER PROCEDURE dbo.SP_GUARDAR_BONIFICACIONES
    @IdCuentaAdministrador INT,
    @IdConfiguracionEsperada INT,
    @BonificacionBosquePrimarioPct DECIMAL(38,28),
    @BonificacionBosqueSecundarioPct DECIMAL(38,28),
    @BonificacionPlantacionPct DECIMAL(38,28),
    @BonificacionRiosQuebradasPct DECIMAL(38,28),
    @BonificacionPorNacientePct DECIMAL(38,28),
    @BonificacionPendienteInclinadaPct DECIMAL(38,28),
    @BonificacionPendienteMuyInclinadaPct DECIMAL(38,28),
    @TopeBonificacionPct DECIMAL(38,28)
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (
        SELECT 1
        FROM (VALUES (@BonificacionBosquePrimarioPct),
                     (@BonificacionBosqueSecundarioPct),
                     (@BonificacionPlantacionPct),
                     (@BonificacionRiosQuebradasPct),
                     (@BonificacionPorNacientePct),
                     (@BonificacionPendienteInclinadaPct),
                     (@BonificacionPendienteMuyInclinadaPct),
                     (@TopeBonificacionPct)) AS p(Valor)
        WHERE Valor IS NULL OR Valor NOT BETWEEN 0 AND 100 OR Valor <> ROUND(Valor, 4, 1)
    )
        THROW 53010, 'Todos los porcentajes son obligatorios, entre 0 y 100 y con hasta cuatro decimales.', 1;

    DECLARE @ValorBonificacionBosquePrimarioPct DECIMAL(7,4) = @BonificacionBosquePrimarioPct;
    DECLARE @ValorBonificacionBosqueSecundarioPct DECIMAL(7,4) = @BonificacionBosqueSecundarioPct;
    DECLARE @ValorBonificacionPlantacionPct DECIMAL(7,4) = @BonificacionPlantacionPct;
    DECLARE @ValorBonificacionRiosQuebradasPct DECIMAL(7,4) = @BonificacionRiosQuebradasPct;
    DECLARE @ValorBonificacionPorNacientePct DECIMAL(7,4) = @BonificacionPorNacientePct;
    DECLARE @ValorBonificacionPendienteInclinadaPct DECIMAL(7,4) = @BonificacionPendienteInclinadaPct;
    DECLARE @ValorBonificacionPendienteMuyInclinadaPct DECIMAL(7,4) = @BonificacionPendienteMuyInclinadaPct;
    DECLARE @ValorTopeBonificacionPct DECIMAL(7,4) = @TopeBonificacionPct;
    DECLARE @IdNuevo INT;
    EXEC dbo.SP_VERSIONAR_CONFIGURACION_PAGO @IdCuentaAdministrador, @IdConfiguracionEsperada,
         N'CambiarBonificaciones', @IdNuevo OUTPUT,
         @BonificacionBosquePrimarioPct = @ValorBonificacionBosquePrimarioPct,
         @BonificacionBosqueSecundarioPct = @ValorBonificacionBosqueSecundarioPct,
         @BonificacionPlantacionPct = @ValorBonificacionPlantacionPct,
         @BonificacionRiosQuebradasPct = @ValorBonificacionRiosQuebradasPct,
         @BonificacionPorNacientePct = @ValorBonificacionPorNacientePct,
         @BonificacionPendienteInclinadaPct = @ValorBonificacionPendienteInclinadaPct,
         @BonificacionPendienteMuyInclinadaPct = @ValorBonificacionPendienteMuyInclinadaPct,
         @TopeBonificacionPct = @ValorTopeBonificacionPct;
    SELECT Id, IdCuentaAdministrador, TarifaPorHectarea, BonificacionBosquePrimarioPct, BonificacionBosqueSecundarioPct, BonificacionPlantacionPct, BonificacionRiosQuebradasPct, BonificacionPorNacientePct, BonificacionPendienteInclinadaPct, BonificacionPendienteMuyInclinadaPct, TopeBonificacionPct, DeduccionPlataformaPct, DeduccionIngenieroPct, VigenciaDesde, VigenciaHasta, FechaCreacion
    FROM dbo.ConfiguracionPago WHERE Id = @IdNuevo;
END;
GO
