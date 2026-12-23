/* =====================================================================
   Gestion de roles del sistema (PBI 39)

   Los roles son fijos: Propietario, IngenieroForestal y Administrador.
   El API depende de sus ids (1, 2 y 3) en RequireRole, por eso no se
   crean ni se eliminan roles desde la aplicacion.

     Consultar roles     -> roles con la cantidad de cuentas de cada uno
     Asignar rol         -> cambia CuentaAcceso.IdRol; la cuenta queda con un unico rol
     Eliminar rol        -> siempre se rechaza: tiene cuentas asignadas o es un rol del sistema

   Reglas al asignar un rol:
     - solo un Administrador activo puede hacerlo
     - el administrador no puede cambiar su propio rol; asi siempre queda
       al menos un administrador activo (el que hace el cambio)
     - un ingeniero con visitas activas no cambia de rol hasta que se reasignen
     - un propietario con fincas registradas no cambia de rol

   Errores 51901 a 51911:
     51901 cuenta de administrador     51907 propietario con fincas
     51902 rol inexistente             51908 rol con cuentas asignadas
     51903 cuenta inexistente          51909 rol del sistema
     51904 cambio del propio rol       51910 parametros requeridos
     51905 la cuenta ya tiene ese rol  51911 transaccion del llamador
     51906 ingeniero con visitas activas
   Las fechas se guardan en UTC, igual que el resto de la base.
   ===================================================================== */

/* ---------------------------------------------------------------------
   Consultar roles (el rol del que consulta lo valida el API)
   --------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE dbo.SP_OBTENER_ROLES_SISTEMA
AS
BEGIN
    SET NOCOUNT ON;

    SELECT r.Id AS IdRol,
           r.Nombre,
           r.Descripcion,
           COUNT(c.Id) AS CuentasTotales,
           SUM(CASE WHEN c.Estado = 'Activa' THEN 1 ELSE 0 END) AS CuentasActivas,
           CAST(CASE WHEN r.Nombre IN (N'Propietario',N'IngenieroForestal',N'Administrador') THEN 1 ELSE 0 END AS BIT) AS EsRolSistema
    FROM dbo.Rol AS r
    LEFT JOIN dbo.CuentaAcceso AS c ON c.IdRol = r.Id
    GROUP BY r.Id, r.Nombre, r.Descripcion
    ORDER BY r.Id;
END;
GO

/* ---------------------------------------------------------------------
   Asignar rol a una cuenta
   --------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE dbo.SP_ASIGNAR_ROL_CUENTA
    @IdCuenta INT,
    @IdRol INT,
    @IdCuentaAdministrador INT,
    @MostrarResultado BIT = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT OFF;
    DECLARE @TranInicial INT = @@TRANCOUNT, @SavepointCreado BIT = 0;
    DECLARE @IdRolAnterior INT, @RolAnterior NVARCHAR(100), @RolNuevo NVARCHAR(100),
            @Ahora DATETIME2(3), @ValorAnterior NVARCHAR(MAX), @ValorNuevo NVARCHAR(MAX);
    BEGIN TRY
        IF XACT_STATE() = -1 THROW 51911, 'La transaccion del llamador debe revertirse antes de continuar.', 1;
        IF @IdCuenta IS NULL OR @IdCuenta <= 0 OR @IdRol IS NULL OR @IdRol <= 0
           OR @IdCuentaAdministrador IS NULL OR @IdCuentaAdministrador <= 0
            THROW 51910, 'Se requieren la cuenta, el rol y la cuenta autenticada del administrador.', 1;
        SET @Ahora = SYSUTCDATETIME();

        IF @TranInicial = 0 BEGIN TRANSACTION;
        ELSE
        BEGIN
            SAVE TRANSACTION AsignarRolCuenta;
            SET @SavepointCreado = 1;
        END;

        -- orden de bloqueo: cuenta del administrador, cuenta afectada
        IF NOT EXISTS
        (
            SELECT 1 FROM dbo.CuentaAcceso AS c WITH (UPDLOCK,HOLDLOCK)
            JOIN dbo.Rol AS r WITH (HOLDLOCK) ON r.Id = c.IdRol
            WHERE c.Id = @IdCuentaAdministrador AND c.Estado = 'Activa' AND r.Nombre = N'Administrador'
        ) THROW 51901, 'Se requiere una cuenta Activa con rol Administrador.', 1;

        SELECT @RolNuevo = Nombre FROM dbo.Rol WITH (HOLDLOCK) WHERE Id = @IdRol;
        IF @RolNuevo IS NULL
            THROW 51902, 'El rol indicado no existe.', 1;

        -- el bloqueo de la cuenta detiene a SP_TOMAR_PROPIEDAD_COLA, SP_ASIGNAR_PROPIEDAD_INGENIERO
        -- y SP_ENVIAR_DECLARACION_PROPIEDAD, que validan el rol de esta misma fila
        SELECT @IdRolAnterior = c.IdRol, @RolAnterior = r.Nombre
        FROM dbo.CuentaAcceso AS c WITH (UPDLOCK,HOLDLOCK)
        JOIN dbo.Rol AS r ON r.Id = c.IdRol
        WHERE c.Id = @IdCuenta;
        IF @IdRolAnterior IS NULL
            THROW 51903, 'La cuenta indicada no existe.', 1;

        IF @IdCuenta = @IdCuentaAdministrador
            THROW 51904, 'El administrador no puede cambiar su propio rol.', 1;
        IF @IdRolAnterior = @IdRol
            THROW 51905, 'La cuenta ya tiene ese rol.', 1;

        IF @RolAnterior = N'IngenieroForestal' AND EXISTS
        (
            SELECT 1 FROM dbo.AsignacionVisita WITH (HOLDLOCK)
            WHERE IdCuentaIngeniero = @IdCuenta AND Estado IN ('PendienteAceptacion','Aceptada','EnVisita')
        ) THROW 51906, 'El ingeniero tiene visitas activas; reasignelas antes de cambiar su rol.', 1;

        IF @RolAnterior = N'Propietario' AND EXISTS
        (
            SELECT 1 FROM dbo.Propiedad WITH (HOLDLOCK) WHERE IdCuentaDueno = @IdCuenta
        ) THROW 51907, 'El propietario tiene fincas registradas; no se puede cambiar su rol.', 1;

        -- solo el rol, nunca la fila completa: CuentaAcceso tiene ClaveHash
        SET @ValorAnterior = (SELECT @IdRolAnterior AS IdRol, @RolAnterior AS Rol FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
        SET @ValorNuevo = (SELECT @IdRol AS IdRol, @RolNuevo AS Rol FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);

        UPDATE dbo.CuentaAcceso SET IdRol = @IdRol WHERE Id = @IdCuenta;

        INSERT dbo.RegistroAuditoria (IdCuentaAcceso,Accion,TipoEntidadAfectada,IdentificadorAfectado,ValorAnterior,ValorNuevo,FechaHora)
            VALUES (@IdCuentaAdministrador,N'AsignarRol',N'CuentaAcceso',@IdCuenta,@ValorAnterior,@ValorNuevo,@Ahora);

        IF @TranInicial = 0 COMMIT TRANSACTION;
        IF @MostrarResultado = 1
            SELECT @IdCuenta AS IdCuenta, @IdRolAnterior AS IdRolAnterior, @RolAnterior AS RolAnterior,
                   @IdRol AS IdRol, @RolNuevo AS Rol;
    END TRY
    BEGIN CATCH
        IF @TranInicial = 0 AND XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        ELSE IF @SavepointCreado = 1 AND XACT_STATE() = 1 ROLLBACK TRANSACTION AsignarRolCuenta;
        THROW;
    END CATCH;
END;
GO

/* ---------------------------------------------------------------------
   Eliminar rol: los tres roles son fijos, asi que siempre se rechaza.
   Primero se informa si tiene cuentas asignadas (PBI 39 CA3).
   --------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE dbo.SP_ELIMINAR_ROL
    @IdRol INT,
    @IdCuentaAdministrador INT
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Nombre NVARCHAR(100);

    IF @IdRol IS NULL OR @IdRol <= 0 OR @IdCuentaAdministrador IS NULL OR @IdCuentaAdministrador <= 0
        THROW 51910, 'Se requieren el rol y la cuenta autenticada del administrador.', 1;

    IF NOT EXISTS
    (
        SELECT 1 FROM dbo.CuentaAcceso AS c
        JOIN dbo.Rol AS r ON r.Id = c.IdRol
        WHERE c.Id = @IdCuentaAdministrador AND c.Estado = 'Activa' AND r.Nombre = N'Administrador'
    ) THROW 51901, 'Se requiere una cuenta Activa con rol Administrador.', 1;

    SELECT @Nombre = Nombre FROM dbo.Rol WHERE Id = @IdRol;
    IF @Nombre IS NULL
        THROW 51902, 'El rol indicado no existe.', 1;

    IF EXISTS (SELECT 1 FROM dbo.CuentaAcceso WHERE IdRol = @IdRol)
        THROW 51908, 'El rol tiene cuentas asignadas; no se puede eliminar.', 1;

    THROW 51909, 'Los roles del sistema no se pueden eliminar.', 1;
END;
GO
