/* =====================================================================
   Seguridad: registro, códigos OTP, inicio de sesión y permisos
   La clave y los códigos llegan siempre como hash; nunca en texto plano.
   Un ingeniero que verifica su correo queda PendienteAprobacion.
   ===================================================================== */
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE [dbo].[SP_CREAR_CUENTA_PROPIETARIO]
    @Identificacion NVARCHAR(30),
    @Nombre NVARCHAR(150),
    @Correo NVARCHAR(254),
    @ClaveHash VARCHAR(512),
    @TipoDocumento VARCHAR(20) = 'Cedula'
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- normalizar los datos de entrada
    SET @Identificacion = LTRIM(RTRIM(@Identificacion));
    SET @Nombre = LTRIM(RTRIM(@Nombre));
    SET @Correo = LOWER(LTRIM(RTRIM(@Correo)));
    SET @TipoDocumento = ISNULL(NULLIF(LTRIM(RTRIM(@TipoDocumento)), ''), 'Cedula');

    -- validar campos obligatorios
    IF NULLIF(@Identificacion, N'') IS NULL
        THROW 50001, 'La identificacion es obligatoria.', 1;

    IF NULLIF(@Nombre, N'') IS NULL
        THROW 50002, 'El nombre es obligatorio.', 1;

    IF NULLIF(@Correo, N'') IS NULL
        THROW 50003, 'El correo es obligatorio.', 1;

    IF NULLIF(LTRIM(RTRIM(@ClaveHash)), '') IS NULL
        THROW 50004, 'El hash de la contrasena es obligatorio.', 1;

    IF @TipoDocumento NOT IN ('Cedula', 'DIMEX', 'Pasaporte')
        THROW 50007, 'El tipo de documento no es valido.', 1;

    DECLARE @IdRol INT;
    DECLARE @IdCuentaAcceso INT;

    SELECT @IdRol = Id
    FROM dbo.Rol
    WHERE Nombre = N'Propietario';

    IF @IdRol IS NULL
        THROW 50005, 'Debe cargar primero el rol Propietario.', 1;

    BEGIN TRY
        BEGIN TRANSACTION;

        INSERT INTO dbo.CuentaAcceso
        (
            IdRol,
            TipoDocumento,
            Identificacion,
            Nombre,
            Correo,
            ClaveHash,
            Estado
        )
        VALUES
        (
            @IdRol,
            @TipoDocumento,
            @Identificacion,
            @Nombre,
            @Correo,
            @ClaveHash,
            'PendienteVerificacion'
        );

        SET @IdCuentaAcceso = CONVERT(INT, SCOPE_IDENTITY());

        INSERT INTO dbo.RegistroAuditoria
        (
            IdCuentaAcceso,
            Accion,
            TipoEntidadAfectada,
            IdentificadorAfectado,
            ValorAnterior,
            ValorNuevo
        )
        VALUES
        (
            @IdCuentaAcceso,
            N'CrearCuenta',
            N'CuentaAcceso',
            @IdCuentaAcceso,
            NULL,
            N'Estado=PendienteVerificacion;Rol=Propietario;TipoDocumento=' + @TipoDocumento
        );

        COMMIT TRANSACTION;

        -- devolver solamente los datos necesarios
        SELECT
            @IdCuentaAcceso AS Id,
            'PendienteVerificacion' AS Estado;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        IF ERROR_NUMBER() IN (2601, 2627)
            THROW 50006,
                'Ya existe una cuenta con ese correo o identificacion.',
                1;

        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE [dbo].[SP_CREAR_CUENTA_INGENIERO_FORESTAL]
    @Identificacion NVARCHAR(30),
    @Nombre NVARCHAR(150),
    @Correo NVARCHAR(254),
    @ClaveHash VARCHAR(512),
    @TipoDocumento VARCHAR(20) = 'Cedula'
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- normalizar los datos de entrada
    SET @Identificacion = LTRIM(RTRIM(@Identificacion));
    SET @Nombre = LTRIM(RTRIM(@Nombre));
    SET @Correo = LOWER(LTRIM(RTRIM(@Correo)));
    SET @TipoDocumento = ISNULL(NULLIF(LTRIM(RTRIM(@TipoDocumento)), ''), 'Cedula');

    -- validar campos obligatorios
    IF NULLIF(@Identificacion, N'') IS NULL
        THROW 50001, 'La identificacion es obligatoria.', 1;

    IF NULLIF(@Nombre, N'') IS NULL
        THROW 50002, 'El nombre es obligatorio.', 1;

    IF NULLIF(@Correo, N'') IS NULL
        THROW 50003, 'El correo es obligatorio.', 1;

    IF NULLIF(LTRIM(RTRIM(@ClaveHash)), '') IS NULL
        THROW 50004, 'El hash de la contrasena es obligatorio.', 1;

    IF @TipoDocumento NOT IN ('Cedula', 'DIMEX', 'Pasaporte')
        THROW 50007, 'El tipo de documento no es valido.', 1;

    DECLARE @IdRol INT;
    DECLARE @IdCuentaAcceso INT;

    SELECT @IdRol = Id
    FROM dbo.Rol
    WHERE Nombre = N'IngenieroForestal';

    IF @IdRol IS NULL
        THROW 50005, 'Debe cargar primero el rol IngenieroForestal.', 1;

    BEGIN TRY
        BEGIN TRANSACTION;

        INSERT INTO dbo.CuentaAcceso
        (
            IdRol,
            TipoDocumento,
            Identificacion,
            Nombre,
            Correo,
            ClaveHash,
            Estado
        )
        VALUES
        (
            @IdRol,
            @TipoDocumento,
            @Identificacion,
            @Nombre,
            @Correo,
            @ClaveHash,
            'PendienteVerificacion'
        );

        SET @IdCuentaAcceso = CONVERT(INT, SCOPE_IDENTITY());

        INSERT INTO dbo.RegistroAuditoria
        (
            IdCuentaAcceso,
            Accion,
            TipoEntidadAfectada,
            IdentificadorAfectado,
            ValorAnterior,
            ValorNuevo
        )
        VALUES
        (
            @IdCuentaAcceso,
            N'CrearCuenta',
            N'CuentaAcceso',
            @IdCuentaAcceso,
            NULL,
            N'Estado=PendienteVerificacion;Rol=IngenieroForestal;TipoDocumento=' + @TipoDocumento
        );

        COMMIT TRANSACTION;

        -- devolver solamente los datos necesarios
        SELECT
            @IdCuentaAcceso AS Id,
            'PendienteVerificacion' AS Estado;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        IF ERROR_NUMBER() IN (2601, 2627)
            THROW 50006,
                'Ya existe una cuenta con ese correo o identificacion.',
                1;

        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE [dbo].[SP_CREAR_TOKEN_OTP]
    @IdCuentaAcceso INT,
    @CodigoHash VARCHAR(512),
    @Proposito VARCHAR(40),
    @VigenciaSegundos INT = 60
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NULLIF(LTRIM(RTRIM(@CodigoHash)), '') IS NULL
        THROW 50101, 'El hash del codigo es obligatorio.', 1;

    IF @Proposito IS NULL
       OR @Proposito NOT IN
       (
           'VerificarRegistro',
           'RecuperarContrasena'
       )
        THROW 50102, 'El proposito del codigo no es valido.', 1;

    IF @VigenciaSegundos IS NULL
       OR @VigenciaSegundos < 1
       OR @VigenciaSegundos > 3600
        THROW 50103, 'La vigencia debe estar entre 1 y 3600 segundos.', 1;

    -- El OTP de registro dura un minuto.
    IF @Proposito = 'VerificarRegistro'
       AND @VigenciaSegundos <> 60
        THROW 50104, 'El codigo de registro debe durar 60 segundos.', 1;

    DECLARE @EstadoCuenta VARCHAR(30);
    DECLARE @FechaEmision DATETIME2(3);
    DECLARE @FechaExpiracion DATETIME2(3);
    DECLARE @IdToken INT;

    BEGIN TRY
        BEGIN TRANSACTION;

        -- Serializar las emisiones correspondientes a esta cuenta.
        SELECT @EstadoCuenta = Estado
        FROM dbo.CuentaAcceso WITH (UPDLOCK, HOLDLOCK)
        WHERE Id = @IdCuentaAcceso;

        IF @EstadoCuenta IS NULL
            THROW 50105, 'La cuenta no existe.', 1;

        IF @Proposito = 'VerificarRegistro'
           AND @EstadoCuenta <> 'PendienteVerificacion'
            THROW 50106, 'La cuenta no esta pendiente de verificacion.', 1;

        IF @Proposito = 'RecuperarContrasena'
           AND @EstadoCuenta <> 'Activa'
            THROW 50107, 'La cuenta no esta activa.', 1;

        SET @FechaEmision = SYSUTCDATETIME();

        SET @FechaExpiracion =
            DATEADD(SECOND, @VigenciaSegundos, @FechaEmision);

        -- Invalidar los codigos anteriores del mismo proposito.
        UPDATE dbo.TokenOTP
        SET Utilizado = 1
        WHERE IdCuentaAcceso = @IdCuentaAcceso
          AND Proposito = @Proposito
          AND Utilizado = 0;

        INSERT INTO dbo.TokenOTP
        (
            IdCuentaAcceso,
            CodigoHash,
            Proposito,
            FechaEmision,
            FechaExpiracion,
            Utilizado
        )
        VALUES
        (
            @IdCuentaAcceso,
            @CodigoHash,
            @Proposito,
            @FechaEmision,
            @FechaExpiracion,
            0
        );

        SET @IdToken = CONVERT(INT, SCOPE_IDENTITY());

        COMMIT TRANSACTION;

        SELECT
            @IdToken AS Id,
            @IdCuentaAcceso AS IdCuentaAcceso,
            @Proposito AS Proposito,
            @FechaEmision AS FechaEmision,
            @FechaExpiracion AS FechaExpiracion;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE [dbo].[SP_OBTENER_TOKEN_OTP]
    @Id INT,
    @IdCuentaAcceso INT,
    @Proposito VARCHAR(40)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        Id,
        IdCuentaAcceso,
        CodigoHash,
        Proposito,
        FechaEmision,
        FechaExpiracion,
        Utilizado
    FROM dbo.TokenOTP
    WHERE Id = @Id
      AND IdCuentaAcceso = @IdCuentaAcceso
      AND Proposito = @Proposito
      AND Utilizado = 0
      AND FechaExpiracion > SYSUTCDATETIME();
END;
GO

CREATE OR ALTER PROCEDURE [dbo].[SP_CONFIRMAR_TOKEN_OTP]
    @Id INT,
    @IdCuentaAcceso INT,
    @Proposito VARCHAR(40),
    @CodigoHashVerificado VARCHAR(512),
    @ClaveHashNueva VARCHAR(512) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @Proposito IS NULL
       OR @Proposito NOT IN
       (
           'VerificarRegistro',
           'RecuperarContrasena'
       )
        THROW 50201, 'El proposito no es valido.', 1;

    IF NULLIF(LTRIM(RTRIM(@CodigoHashVerificado)), '') IS NULL
        THROW 50202, 'Debe indicar el hash verificado por el backend.', 1;

    IF @Proposito = 'RecuperarContrasena'
       AND NULLIF(LTRIM(RTRIM(@ClaveHashNueva)), '') IS NULL
        THROW 50203, 'El hash de la nueva contrasena es obligatorio.', 1;

    IF @Proposito = 'VerificarRegistro'
       AND @ClaveHashNueva IS NOT NULL
        THROW 50204, 'La verificacion de registro no cambia la contrasena.', 1;

    DECLARE @EstadoAnterior VARCHAR(30);
    DECLARE @EstadoNuevo VARCHAR(30) = 'Activa';
    DECLARE @NombreRol NVARCHAR(50);
    DECLARE @Accion NVARCHAR(100);
    DECLARE @ValorAnterior NVARCHAR(MAX);
    DECLARE @ValorNuevo NVARCHAR(MAX);

    BEGIN TRY
        BEGIN TRANSACTION;

        -- mismo orden de bloqueo utilizado al emitir OTP
        -- primero la cuenta y despues sus tokens
        SELECT @EstadoAnterior = cuenta.Estado,
               @NombreRol = rol.Nombre
        FROM dbo.CuentaAcceso AS cuenta WITH (UPDLOCK, HOLDLOCK)
        INNER JOIN dbo.Rol AS rol ON rol.Id = cuenta.IdRol
        WHERE cuenta.Id = @IdCuentaAcceso;

        IF @EstadoAnterior IS NULL
            THROW 50205, 'La cuenta no existe.', 1;

        IF @Proposito = 'VerificarRegistro'
           AND @EstadoAnterior <> 'PendienteVerificacion'
            THROW 50206, 'La cuenta no esta pendiente de verificacion.', 1;

        IF @Proposito = 'RecuperarContrasena'
           AND @EstadoAnterior <> 'Activa'
            THROW 50207, 'La cuenta no esta activa.', 1;

        -- consumir exclusivamente el token que verifico el backend
        -- la comparacion binaria evita ignorar mayusculas o espacios
        UPDATE dbo.TokenOTP
        SET Utilizado = 1
        WHERE Id = @Id
          AND IdCuentaAcceso = @IdCuentaAcceso
          AND Proposito = @Proposito
          AND Utilizado = 0
          AND FechaExpiracion > SYSUTCDATETIME()
          AND CONVERT(VARBINARY(512), CodigoHash)
              = CONVERT(VARBINARY(512), @CodigoHashVerificado);

        IF @@ROWCOUNT <> 1
            THROW 50208, 'El codigo no esta disponible o ha expirado.', 1;

        IF @Proposito = 'VerificarRegistro'
        BEGIN
            IF @NombreRol = N'IngenieroForestal'
                SET @EstadoNuevo = 'PendienteAprobacion';

            UPDATE dbo.CuentaAcceso
            SET Estado = @EstadoNuevo
            WHERE Id = @IdCuentaAcceso;

            SET @Accion = N'VerificarRegistro';
            SET @ValorAnterior = N'Estado=PendienteVerificacion';
            SET @ValorNuevo = N'Estado=' + @EstadoNuevo;
        END
        ELSE
        BEGIN
            UPDATE dbo.CuentaAcceso
            SET ClaveHash = @ClaveHashNueva
            WHERE Id = @IdCuentaAcceso;

            SET @Accion = N'RecuperarContrasena';
            SET @ValorAnterior = NULL;
            SET @ValorNuevo = N'Contrasena actualizada mediante OTP';
        END;

        -- invalidar cualquier otro token del mismo proposito
        UPDATE dbo.TokenOTP
        SET Utilizado = 1
        WHERE IdCuentaAcceso = @IdCuentaAcceso
          AND Proposito = @Proposito
          AND Utilizado = 0;

        INSERT INTO dbo.RegistroAuditoria
        (
            IdCuentaAcceso,
            Accion,
            TipoEntidadAfectada,
            IdentificadorAfectado,
            ValorAnterior,
            ValorNuevo
        )
        VALUES
        (
            @IdCuentaAcceso,
            @Accion,
            N'CuentaAcceso',
            @IdCuentaAcceso,
            @ValorAnterior,
            @ValorNuevo
        );

        COMMIT TRANSACTION;

        SELECT
            @IdCuentaAcceso AS Id,
            @EstadoNuevo AS Estado,
            @Proposito AS Proposito,
            CAST(1 AS BIT) AS Confirmado;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE [dbo].[SP_OBTENER_CUENTA_POR_CORREO]
    @Correo NVARCHAR(254)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        cuenta.Id,
        cuenta.IdRol,
        rol.Nombre AS NombreRol,
        cuenta.Identificacion,
        cuenta.Nombre,
        cuenta.Correo,
        cuenta.ClaveHash,
        cuenta.Estado,
        cuenta.FechaCreacion
    FROM dbo.CuentaAcceso AS cuenta
    INNER JOIN dbo.Rol AS rol
        ON rol.Id = cuenta.IdRol
    WHERE cuenta.Correo = LOWER(LTRIM(RTRIM(@Correo)));
END;
GO

CREATE OR ALTER PROCEDURE [dbo].[SP_OBTENER_PERMISOS_POR_CUENTA]
    @IdCuentaAcceso INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        permiso.Id,
        permiso.Nombre,
        permiso.Descripcion
    FROM dbo.CuentaAcceso AS cuenta
    INNER JOIN dbo.RolPermiso AS relacion
        ON relacion.IdRol = cuenta.IdRol
    INNER JOIN dbo.Permiso AS permiso
        ON permiso.Id = relacion.IdPermiso
    WHERE cuenta.Id = @IdCuentaAcceso
      AND cuenta.Estado = 'Activa'
    ORDER BY permiso.Nombre;
END;
GO

CREATE OR ALTER PROCEDURE [dbo].[SP_OBTENER_ROLES]
AS
BEGIN
    SET NOCOUNT ON;

    SELECT Id, Nombre, Descripcion
    FROM dbo.Rol
    ORDER BY Nombre;
END;
GO
