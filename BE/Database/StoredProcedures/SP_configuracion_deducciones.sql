-- Compatibilidad con consumidores de 143/144.
CREATE OR ALTER PROCEDURE dbo.SP_VERIFICAR_ADMIN_DEDUCCIONES
    @IdCuentaAdministrador INT
AS
BEGIN
    SET NOCOUNT ON;
    EXEC dbo.SP_VERIFICAR_ADMIN_CONFIGURACION_PAGO @IdCuentaAdministrador;
END;
GO

CREATE OR ALTER PROCEDURE dbo.SP_OBTENER_DEDUCCIONES_VIGENTES
    @IdCuentaAdministrador INT
AS
BEGIN
    SET NOCOUNT ON;
    EXEC dbo.SP_VERIFICAR_ADMIN_CONFIGURACION_PAGO @IdCuentaAdministrador;

    DECLARE @Ahora DATETIME2(3) = SYSUTCDATETIME();
    DECLARE @Id INT, @Plataforma DECIMAL(7,4), @Ingeniero DECIMAL(7,4);
    SELECT @Id = Id, @Plataforma = DeduccionPlataformaPct, @Ingeniero = DeduccionIngenieroPct
    FROM dbo.ConfiguracionPago WITH (HOLDLOCK)
    WHERE VigenciaDesde <= @Ahora AND (VigenciaHasta IS NULL OR @Ahora < VigenciaHasta);

    IF @@ROWCOUNT <> 1
        THROW 53000, 'Debe existir exactamente una configuracion vigente.', 1;

    SELECT @Id AS Id, @Plataforma AS DeduccionPlataformaPct, @Ingeniero AS DeduccionIngenieroPct;
END;

GO
CREATE OR ALTER PROCEDURE dbo.SP_GUARDAR_DEDUCCIONES
    @IdCuentaAdministrador INT,
    @IdConfiguracionEsperada INT,
    @DeduccionPlataformaPct DECIMAL(38,28),
    @DeduccionIngenieroPct DECIMAL(38,28)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT OFF;

    IF @DeduccionPlataformaPct IS NULL OR @DeduccionIngenieroPct IS NULL
       OR @DeduccionPlataformaPct NOT BETWEEN 0 AND 100
       OR @DeduccionIngenieroPct NOT BETWEEN 0 AND 100
       OR @DeduccionPlataformaPct <> ROUND(@DeduccionPlataformaPct, 4)
       OR @DeduccionIngenieroPct <> ROUND(@DeduccionIngenieroPct, 4)
        THROW 53010, 'Las deducciones deben estar entre 0 y 100, con maximo cuatro decimales.', 1;

    IF CONVERT(DECIMAL(7,4), @DeduccionPlataformaPct) + CONVERT(DECIMAL(7,4), @DeduccionIngenieroPct) > 100
        THROW 53010, 'La suma de las deducciones no puede superar 100 por ciento.', 1;

    DECLARE @IdNuevo INT;
    DECLARE @Plataforma DECIMAL(7,4) = @DeduccionPlataformaPct, @Ingeniero DECIMAL(7,4) = @DeduccionIngenieroPct;
    EXEC dbo.SP_VERSIONAR_CONFIGURACION_PAGO @IdCuentaAdministrador, @IdConfiguracionEsperada,
         N'CambiarDeducciones', @IdNuevo OUTPUT,
         @DeduccionPlataformaPct = @Plataforma, @DeduccionIngenieroPct = @Ingeniero;

    SELECT @IdNuevo AS Id, @Plataforma AS DeduccionPlataformaPct, @Ingeniero AS DeduccionIngenieroPct;
END;
GO
