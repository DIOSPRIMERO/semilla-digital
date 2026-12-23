/* =====================================================================
   Gestion de usuarios del administrador (PBI 38)

     Consultar usuarios -> nombre, correo, rol y estado, con filtros
     Crear usuario      -> la cuenta queda Activa con el rol indicado
     Modificar usuario  -> tipo de documento, identificacion, nombre y correo
                           (el rol se cambia con SP_ASIGNAR_ROL_CUENTA)
     Cambiar estado     -> Desactivar: Activa o PendienteVerificacion -> Inactiva
                           Activar:    Inactiva -> Activa
                           Aprobar:    PendienteAprobacion -> Activa (solo ingenieros)
                           Rechazar:   PendienteAprobacion -> Inactiva

   Nunca se borran cuentas: al desactivar se conservan sus fincas, visitas
   y registros de auditoria. El login ya rechaza toda cuenta que no este Activa.

   Requiere las propuestas 04 (estado PendienteAprobacion) y 11 (TipoDocumento)
   ya aplicadas en la base.

   Reglas:
     - solo un Administrador activo puede hacer cambios
     - el administrador no puede desactivar su propia cuenta; asi siempre
       queda al menos un administrador activo (el que hace el cambio)
     - un ingeniero con visitas activas no se desactiva hasta que se reasignen
     - el correo y la identificacion no se repiten (UQ de CuentaAcceso)

   Errores 52001 a 52013:
     52001 cuenta de administrador     52007 ingeniero con visitas activas
     52002 rol inexistente             52008 el estado no permite la accion
     52003 correo repetido             52009 solo se aprueban ingenieros
     52004 identificacion repetida     52010 accion no valida
     52005 cuenta inexistente          52011 parametros requeridos
     52006 accion sobre la propia cuenta 52012 transaccion del llamador
     52013 tipo de documento no valido
   Las fechas se guardan en UTC, igual que el resto de la base.
   ===================================================================== */

/* ---------------------------------------------------------------------
   Consultar usuarios (el rol del que consulta lo valida el API)
   --------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE dbo.SP_OBTENER_USUARIOS
    @IdRol INT = NULL,
    @Estado VARCHAR(30) = NULL,
    @Busqueda NVARCHAR(254) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET @Busqueda = NULLIF(LTRIM(RTRIM(@Busqueda)), N'');

    -- nunca devuelve ClaveHash
    SELECT c.Id AS IdCuenta,
           c.IdRol,
           r.Nombre AS NombreRol,
           c.TipoDocumento,
           c.Identificacion,
           c.Nombre,
           c.Correo,
           c.Estado,
           c.FechaCreacion,
           (SELECT COUNT(*) FROM dbo.Propiedad AS p WHERE p.IdCuentaDueno = c.Id) AS CantidadFincas,
           (SELECT COUNT(*) FROM dbo.AsignacionVisita AS a
            WHERE a.IdCuentaIngeniero = c.Id AND a.Estado IN ('PendienteAceptacion','Aceptada','EnVisita')) AS VisitasActivas
    FROM dbo.CuentaAcceso AS c
    JOIN dbo.Rol AS r ON r.Id = c.IdRol
    WHERE (@IdRol IS NULL OR c.IdRol = @IdRol)
      AND (@Estado IS NULL OR c.Estado = @Estado)
      AND (@Busqueda IS NULL OR c.Nombre LIKE N'%' + @Busqueda + N'%' OR c.Correo LIKE N'%' + @Busqueda + N'%')
    ORDER BY c.Nombre, c.Id;
END;
GO

/* ---------------------------------------------------------------------
   Crear usuario: el backend valida los datos y envia la clave ya en SHA-256
   --------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE dbo.SP_CREAR_USUARIO
    @IdRol INT,
    @TipoDocumento VARCHAR(20),
    @Identificacion NVARCHAR(30),
    @Nombre NVARCHAR(150),
    @Correo NVARCHAR(254),
    @ClaveHash VARCHAR(256),
    @IdCuentaAdministrador INT,
    @MostrarResultado BIT = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT OFF;
    DECLARE @TranInicial INT = @@TRANCOUNT, @SavepointCreado BIT = 0;
    DECLARE @IdCuenta INT, @Rol NVARCHAR(100), @Ahora DATETIME2(3), @ValorNuevo NVARCHAR(MAX);
    BEGIN TRY
        IF XACT_STATE() = -1 THROW 52012, 'La transaccion del llamador debe revertirse antes de continuar.', 1;
        SET @Identificacion = NULLIF(LTRIM(RTRIM(@Identificacion)), N'');
        SET @Nombre = NULLIF(LTRIM(RTRIM(@Nombre)), N'');
        SET @Correo = NULLIF(LOWER(LTRIM(RTRIM(@Correo))), N'');
        IF @IdRol IS NULL OR @IdRol <= 0 OR @Identificacion IS NULL OR @Nombre IS NULL OR @Correo IS NULL
           OR NULLIF(LTRIM(RTRIM(@ClaveHash)), '') IS NULL OR @IdCuentaAdministrador IS NULL OR @IdCuentaAdministrador <= 0
            THROW 52011, 'Se requieren el rol, la identificacion, el nombre, el correo, la clave y la cuenta del administrador.', 1;
        IF @TipoDocumento IS NULL OR @TipoDocumento NOT IN ('Cedula','DIMEX','Pasaporte')
            THROW 52013, 'El tipo de documento no es valido.', 1;
        SET @Ahora = SYSUTCDATETIME();

        IF @TranInicial = 0 BEGIN TRANSACTION;
        ELSE
        BEGIN
            SAVE TRANSACTION CrearUsuario;
            SET @SavepointCreado = 1;
        END;

        IF NOT EXISTS
        (
            SELECT 1 FROM dbo.CuentaAcceso AS c WITH (UPDLOCK,HOLDLOCK)
            JOIN dbo.Rol AS r WITH (HOLDLOCK) ON r.Id = c.IdRol
            WHERE c.Id = @IdCuentaAdministrador AND c.Estado = 'Activa' AND r.Nombre = N'Administrador'
        ) THROW 52001, 'Se requiere una cuenta Activa con rol Administrador.', 1;

        SELECT @Rol = Nombre FROM dbo.Rol WITH (HOLDLOCK) WHERE Id = @IdRol;
        IF @Rol IS NULL
            THROW 52002, 'El rol indicado no existe.', 1;

        IF EXISTS (SELECT 1 FROM dbo.CuentaAcceso WITH (UPDLOCK,HOLDLOCK) WHERE Correo = @Correo)
            THROW 52003, 'Ya existe una cuenta con ese correo.', 1;
        IF EXISTS (SELECT 1 FROM dbo.CuentaAcceso WITH (UPDLOCK,HOLDLOCK) WHERE Identificacion = @Identificacion)
            THROW 52004, 'Ya existe una cuenta con esa identificacion.', 1;

        INSERT dbo.CuentaAcceso (IdRol,TipoDocumento,Identificacion,Nombre,Correo,ClaveHash,Estado,FechaCreacion)
            VALUES (@IdRol,@TipoDocumento,@Identificacion,@Nombre,@Correo,@ClaveHash,'Activa',@Ahora);
        SET @IdCuenta = CONVERT(INT,SCOPE_IDENTITY());

        -- sin ClaveHash
        SET @ValorNuevo = (SELECT @IdRol AS IdRol, @Rol AS Rol, @TipoDocumento AS TipoDocumento, @Identificacion AS Identificacion, @Nombre AS Nombre,
                                  @Correo AS Correo, 'Activa' AS Estado FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
        INSERT dbo.RegistroAuditoria (IdCuentaAcceso,Accion,TipoEntidadAfectada,IdentificadorAfectado,ValorAnterior,ValorNuevo,FechaHora)
            VALUES (@IdCuentaAdministrador,N'CrearUsuario',N'CuentaAcceso',@IdCuenta,NULL,@ValorNuevo,@Ahora);

        IF @TranInicial = 0 COMMIT TRANSACTION;
        IF @MostrarResultado = 1
            SELECT @IdCuenta AS IdCuenta, 'Activa' AS Estado;
    END TRY
    BEGIN CATCH
        IF @TranInicial = 0 AND XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        ELSE IF @SavepointCreado = 1 AND XACT_STATE() = 1 ROLLBACK TRANSACTION CrearUsuario;
        -- carrera contra otro registro con el mismo correo o identificacion
        IF ERROR_NUMBER() IN (2601,2627)
        BEGIN
            IF ERROR_MESSAGE() LIKE '%Correo%' THROW 52003, 'Ya existe una cuenta con ese correo.', 1;
            THROW 52004, 'Ya existe una cuenta con esa identificacion.', 1;
        END;
        THROW;
    END CATCH;
END;
GO

/* ---------------------------------------------------------------------
   Modificar los datos de un usuario
   --------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE dbo.SP_MODIFICAR_USUARIO
    @IdCuenta INT,
    @TipoDocumento VARCHAR(20),
    @Identificacion NVARCHAR(30),
    @Nombre NVARCHAR(150),
    @Correo NVARCHAR(254),
    @IdCuentaAdministrador INT,
    @MostrarResultado BIT = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT OFF;
    DECLARE @TranInicial INT = @@TRANCOUNT, @SavepointCreado BIT = 0;
    DECLARE @Ahora DATETIME2(3), @ValorAnterior NVARCHAR(MAX), @ValorNuevo NVARCHAR(MAX);
    BEGIN TRY
        IF XACT_STATE() = -1 THROW 52012, 'La transaccion del llamador debe revertirse antes de continuar.', 1;
        SET @Identificacion = NULLIF(LTRIM(RTRIM(@Identificacion)), N'');
        SET @Nombre = NULLIF(LTRIM(RTRIM(@Nombre)), N'');
        SET @Correo = NULLIF(LOWER(LTRIM(RTRIM(@Correo))), N'');
        IF @IdCuenta IS NULL OR @IdCuenta <= 0 OR @Identificacion IS NULL OR @Nombre IS NULL OR @Correo IS NULL
           OR @IdCuentaAdministrador IS NULL OR @IdCuentaAdministrador <= 0
            THROW 52011, 'Se requieren la cuenta, la identificacion, el nombre, el correo y la cuenta del administrador.', 1;
        IF @TipoDocumento IS NULL OR @TipoDocumento NOT IN ('Cedula','DIMEX','Pasaporte')
            THROW 52013, 'El tipo de documento no es valido.', 1;
        SET @Ahora = SYSUTCDATETIME();

        IF @TranInicial = 0 BEGIN TRANSACTION;
        ELSE
        BEGIN
            SAVE TRANSACTION ModificarUsuario;
            SET @SavepointCreado = 1;
        END;

        -- orden de bloqueo: cuenta del administrador, cuenta afectada
        IF NOT EXISTS
        (
            SELECT 1 FROM dbo.CuentaAcceso AS c WITH (UPDLOCK,HOLDLOCK)
            JOIN dbo.Rol AS r WITH (HOLDLOCK) ON r.Id = c.IdRol
            WHERE c.Id = @IdCuentaAdministrador AND c.Estado = 'Activa' AND r.Nombre = N'Administrador'
        ) THROW 52001, 'Se requiere una cuenta Activa con rol Administrador.', 1;

        SET @ValorAnterior = (SELECT TipoDocumento, Identificacion, Nombre, Correo FROM dbo.CuentaAcceso WITH (UPDLOCK,HOLDLOCK)
                              WHERE Id = @IdCuenta FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
        IF @ValorAnterior IS NULL
            THROW 52005, 'La cuenta indicada no existe.', 1;

        IF EXISTS (SELECT 1 FROM dbo.CuentaAcceso WITH (UPDLOCK,HOLDLOCK) WHERE Correo = @Correo AND Id <> @IdCuenta)
            THROW 52003, 'Ya existe una cuenta con ese correo.', 1;
        IF EXISTS (SELECT 1 FROM dbo.CuentaAcceso WITH (UPDLOCK,HOLDLOCK) WHERE Identificacion = @Identificacion AND Id <> @IdCuenta)
            THROW 52004, 'Ya existe una cuenta con esa identificacion.', 1;

        UPDATE dbo.CuentaAcceso SET TipoDocumento = @TipoDocumento, Identificacion = @Identificacion, Nombre = @Nombre, Correo = @Correo
        WHERE Id = @IdCuenta;

        SET @ValorNuevo = (SELECT @TipoDocumento AS TipoDocumento, @Identificacion AS Identificacion, @Nombre AS Nombre, @Correo AS Correo
                           FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
        INSERT dbo.RegistroAuditoria (IdCuentaAcceso,Accion,TipoEntidadAfectada,IdentificadorAfectado,ValorAnterior,ValorNuevo,FechaHora)
            VALUES (@IdCuentaAdministrador,N'ModificarUsuario',N'CuentaAcceso',@IdCuenta,@ValorAnterior,@ValorNuevo,@Ahora);

        IF @TranInicial = 0 COMMIT TRANSACTION;
        IF @MostrarResultado = 1
            SELECT c.Id AS IdCuenta, c.Estado FROM dbo.CuentaAcceso AS c WHERE c.Id = @IdCuenta;
    END TRY
    BEGIN CATCH
        IF @TranInicial = 0 AND XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        ELSE IF @SavepointCreado = 1 AND XACT_STATE() = 1 ROLLBACK TRANSACTION ModificarUsuario;
        IF ERROR_NUMBER() IN (2601,2627)
        BEGIN
            IF ERROR_MESSAGE() LIKE '%Correo%' THROW 52003, 'Ya existe una cuenta con ese correo.', 1;
            THROW 52004, 'Ya existe una cuenta con esa identificacion.', 1;
        END;
        THROW;
    END CATCH;
END;
GO

/* ---------------------------------------------------------------------
   Desactivar, activar, aprobar o rechazar una cuenta
   --------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE dbo.SP_CAMBIAR_ESTADO_USUARIO
    @IdCuenta INT,
    @Accion VARCHAR(20),
    @IdCuentaAdministrador INT,
    @MostrarResultado BIT = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT OFF;
    DECLARE @TranInicial INT = @@TRANCOUNT, @SavepointCreado BIT = 0;
    DECLARE @EstadoAnterior VARCHAR(30), @EstadoNuevo VARCHAR(30), @Rol NVARCHAR(100), @Ahora DATETIME2(3),
            @ValorAnterior NVARCHAR(MAX), @ValorNuevo NVARCHAR(MAX), @AccionAuditoria NVARCHAR(100);
    BEGIN TRY
        IF XACT_STATE() = -1 THROW 52012, 'La transaccion del llamador debe revertirse antes de continuar.', 1;
        IF @IdCuenta IS NULL OR @IdCuenta <= 0 OR @IdCuentaAdministrador IS NULL OR @IdCuentaAdministrador <= 0
            THROW 52011, 'Se requieren la cuenta y la cuenta del administrador.', 1;
        IF @Accion IS NULL OR @Accion NOT IN ('Desactivar','Activar','Aprobar','Rechazar')
            THROW 52010, 'La accion no es valida.', 1;
        SET @Ahora = SYSUTCDATETIME();

        IF @TranInicial = 0 BEGIN TRANSACTION;
        ELSE
        BEGIN
            SAVE TRANSACTION CambiarEstadoUsuario;
            SET @SavepointCreado = 1;
        END;

        -- orden de bloqueo: cuenta del administrador, cuenta afectada, asignaciones
        IF NOT EXISTS
        (
            SELECT 1 FROM dbo.CuentaAcceso AS c WITH (UPDLOCK,HOLDLOCK)
            JOIN dbo.Rol AS r WITH (HOLDLOCK) ON r.Id = c.IdRol
            WHERE c.Id = @IdCuentaAdministrador AND c.Estado = 'Activa' AND r.Nombre = N'Administrador'
        ) THROW 52001, 'Se requiere una cuenta Activa con rol Administrador.', 1;

        -- el bloqueo de la cuenta detiene a los SP de la cola y de asignaciones, que validan esta misma fila
        SELECT @EstadoAnterior = c.Estado, @Rol = r.Nombre
        FROM dbo.CuentaAcceso AS c WITH (UPDLOCK,HOLDLOCK)
        JOIN dbo.Rol AS r ON r.Id = c.IdRol
        WHERE c.Id = @IdCuenta;
        IF @EstadoAnterior IS NULL
            THROW 52005, 'La cuenta indicada no existe.', 1;
        IF @IdCuenta = @IdCuentaAdministrador
            THROW 52006, 'El administrador no puede cambiar el estado de su propia cuenta.', 1;

        SET @EstadoNuevo = CASE
            WHEN @Accion = 'Desactivar' AND @EstadoAnterior IN ('Activa','PendienteVerificacion') THEN 'Inactiva'
            WHEN @Accion = 'Activar'    AND @EstadoAnterior = 'Inactiva'                          THEN 'Activa'
            WHEN @Accion = 'Aprobar'    AND @EstadoAnterior = 'PendienteAprobacion'               THEN 'Activa'
            WHEN @Accion = 'Rechazar'   AND @EstadoAnterior = 'PendienteAprobacion'               THEN 'Inactiva'
        END;
        IF @EstadoNuevo IS NULL
            THROW 52008, 'El estado actual de la cuenta no permite esta accion.', 1;
        IF @Accion = 'Aprobar' AND @Rol <> N'IngenieroForestal'
            THROW 52009, 'Solo se aprueban cuentas de ingeniero forestal.', 1;

        IF @Accion = 'Desactivar' AND EXISTS
        (
            SELECT 1 FROM dbo.AsignacionVisita WITH (HOLDLOCK)
            WHERE IdCuentaIngeniero = @IdCuenta AND Estado IN ('PendienteAceptacion','Aceptada','EnVisita')
        ) THROW 52007, 'El ingeniero tiene visitas activas; reasignelas antes de desactivar su cuenta.', 1;

        UPDATE dbo.CuentaAcceso SET Estado = @EstadoNuevo WHERE Id = @IdCuenta;

        SET @AccionAuditoria = CONCAT(@Accion, N'Usuario');
        SET @ValorAnterior = (SELECT @EstadoAnterior AS Estado FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
        SET @ValorNuevo = (SELECT @EstadoNuevo AS Estado FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
        INSERT dbo.RegistroAuditoria (IdCuentaAcceso,Accion,TipoEntidadAfectada,IdentificadorAfectado,ValorAnterior,ValorNuevo,FechaHora)
            VALUES (@IdCuentaAdministrador,@AccionAuditoria,N'CuentaAcceso',@IdCuenta,@ValorAnterior,@ValorNuevo,@Ahora);

        IF @TranInicial = 0 COMMIT TRANSACTION;
        IF @MostrarResultado = 1
            SELECT @IdCuenta AS IdCuenta, @EstadoNuevo AS Estado;
    END TRY
    BEGIN CATCH
        IF @TranInicial = 0 AND XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        ELSE IF @SavepointCreado = 1 AND XACT_STATE() = 1 ROLLBACK TRANSACTION CambiarEstadoUsuario;
        THROW;
    END CATCH;
END;
GO
