/* =====================================================================
   Catálogos del sistema (tipo de superficie, vegetación y uso de suelo)

     Listar         -> todos los ítems, o solo los activos para los formularios
     Guardar        -> agrega o edita un ítem que no es del sistema
     Cambiar estado -> activa o desactiva cualquier ítem

   Reglas:
     - los códigos de superficie y vegetación los usa el cálculo del pago:
       no se agregan ni se editan, solo se activan o desactivan
     - cada catálogo conserva al menos un ítem activo
     - desactivar no cambia las declaraciones que ya usan ese valor

   Errores 52401 a 52406:
     52401 el ítem no existe        52404 descripción repetida
     52402 ítem del sistema         52405 último ítem activo
     52403 código repetido          52406 datos requeridos
   ===================================================================== */
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE dbo.SP_LISTAR_CATALOGO_ITEMS
    @SoloActivos BIT = 0
AS
BEGIN
    SET NOCOUNT ON;
    SELECT Id, Catalogo, Codigo, Descripcion, EsSistema, Activo
    FROM dbo.CatalogoItem
    WHERE @SoloActivos = 0 OR Activo = 1
    ORDER BY Catalogo, Orden, Id;
END;
GO

CREATE OR ALTER PROCEDURE dbo.SP_GUARDAR_CATALOGO_ITEM
    @IdCuentaAcceso INT,
    @Id INT = NULL,              -- NULL agrega, con valor edita
    @Catalogo VARCHAR(20),
    @Codigo VARCHAR(40),
    @Descripcion NVARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @Antes NVARCHAR(MAX), @Despues NVARCHAR(MAX), @EsSistema BIT, @Accion NVARCHAR(100);

    EXEC dbo.SP_VERIFICAR_CUENTA_ROL @IdCuentaAcceso, N'Administrador';

    SET @Codigo = NULLIF(LTRIM(RTRIM(@Codigo)), '');
    SET @Descripcion = NULLIF(LTRIM(RTRIM(@Descripcion)), N'');
    IF @Codigo IS NULL OR @Descripcion IS NULL OR @Catalogo IS NULL
        THROW 52406, 'Se requieren el catalogo, el codigo y la descripcion.', 1;
    IF @Catalogo <> 'UsoSuelo'
        THROW 52402, 'Este catalogo lo usa el calculo del pago y no se puede editar.', 1;

    BEGIN TRY
        BEGIN TRANSACTION;

        IF @Id IS NOT NULL
        BEGIN
            SELECT @EsSistema = EsSistema FROM dbo.CatalogoItem WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @Id AND Catalogo = @Catalogo;
            IF @EsSistema IS NULL
                THROW 52401, 'El item no existe.', 1;
            IF @EsSistema = 1
                THROW 52402, 'Este catalogo lo usa el calculo del pago y no se puede editar.', 1;
        END;

        IF EXISTS (SELECT 1 FROM dbo.CatalogoItem WITH (UPDLOCK, HOLDLOCK)
                   WHERE Catalogo = @Catalogo AND Codigo = @Codigo AND (@Id IS NULL OR Id <> @Id))
            THROW 52403, 'Ya existe un item con ese codigo.', 1;
        IF EXISTS (SELECT 1 FROM dbo.CatalogoItem WITH (UPDLOCK, HOLDLOCK)
                   WHERE Catalogo = @Catalogo AND Descripcion = @Descripcion AND (@Id IS NULL OR Id <> @Id))
            THROW 52404, 'Ya existe un item con esa descripcion.', 1;

        IF @Id IS NULL
        BEGIN
            SET @Accion = N'AgregarItemCatalogo';
            INSERT dbo.CatalogoItem (Catalogo, Codigo, Descripcion, Orden)
            SELECT @Catalogo, @Codigo, @Descripcion, ISNULL(MAX(Orden), 0) + 1
            FROM dbo.CatalogoItem WHERE Catalogo = @Catalogo;
            SET @Id = CONVERT(INT, SCOPE_IDENTITY());
        END
        ELSE
        BEGIN
            SET @Accion = N'EditarItemCatalogo';
            SET @Antes = (SELECT Catalogo, Codigo, Descripcion FROM dbo.CatalogoItem WHERE Id = @Id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
            UPDATE dbo.CatalogoItem SET Codigo = @Codigo, Descripcion = @Descripcion WHERE Id = @Id;
        END;

        SET @Despues = (SELECT Catalogo, Codigo, Descripcion FROM dbo.CatalogoItem WHERE Id = @Id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
        INSERT dbo.RegistroAuditoria (IdCuentaAcceso, Accion, TipoEntidadAfectada, IdentificadorAfectado, ValorAnterior, ValorNuevo)
        VALUES (@IdCuentaAcceso, @Accion, N'CatalogoItem', @Id, @Antes, @Despues);

        COMMIT TRANSACTION;
        SELECT Id, Catalogo, Codigo, Descripcion, EsSistema, Activo FROM dbo.CatalogoItem WHERE Id = @Id;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE dbo.SP_CAMBIAR_ESTADO_CATALOGO_ITEM
    @IdCuentaAcceso INT,
    @Id INT,
    @Activo BIT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @Catalogo VARCHAR(20), @ActivoAnterior BIT, @Accion NVARCHAR(100), @Antes NVARCHAR(MAX), @Despues NVARCHAR(MAX);

    EXEC dbo.SP_VERIFICAR_CUENTA_ROL @IdCuentaAcceso, N'Administrador';
    IF @Activo IS NULL
        THROW 52406, 'Se requieren el item y el estado.', 1;

    BEGIN TRY
        BEGIN TRANSACTION;

        SELECT @Catalogo = Catalogo FROM dbo.CatalogoItem WHERE Id = @Id;
        IF @Catalogo IS NULL
            THROW 52401, 'El item no existe.', 1;

        -- bloquea todo el catálogo para que dos cambios a la vez no lo dejen sin ítems activos
        DECLARE @Activos INT;
        SELECT @Activos = SUM(CONVERT(INT, Activo)) FROM dbo.CatalogoItem WITH (UPDLOCK, HOLDLOCK) WHERE Catalogo = @Catalogo;
        SELECT @ActivoAnterior = Activo FROM dbo.CatalogoItem WHERE Id = @Id;

        IF @ActivoAnterior <> @Activo
        BEGIN
            IF @Activo = 0 AND @Activos <= 1
                THROW 52405, 'El catalogo debe conservar al menos un item activo.', 1;

            SET @Antes = (SELECT Descripcion, Activo FROM dbo.CatalogoItem WHERE Id = @Id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
            UPDATE dbo.CatalogoItem SET Activo = @Activo WHERE Id = @Id;
            SET @Despues = (SELECT Descripcion, Activo FROM dbo.CatalogoItem WHERE Id = @Id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
            SET @Accion = CASE WHEN @Activo = 1 THEN N'ActivarItemCatalogo' ELSE N'DesactivarItemCatalogo' END;

            INSERT dbo.RegistroAuditoria (IdCuentaAcceso, Accion, TipoEntidadAfectada, IdentificadorAfectado, ValorAnterior, ValorNuevo)
            VALUES (@IdCuentaAcceso, @Accion, N'CatalogoItem', @Id, @Antes, @Despues);
        END;

        COMMIT TRANSACTION;
        SELECT Id, Catalogo, Codigo, Descripcion, EsSistema, Activo FROM dbo.CatalogoItem WHERE Id = @Id;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;
GO
