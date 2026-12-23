/* =====================================================================
   Bloque de cola y asignaciones
   Tareas: #68, #69, #70, #72, #73, #74, #149 (y apoyo a #78)

   Sigue las convenciones de SP_ENVIAR_DECLARACION_PROPIEDAD:
   - XACT_ABORT OFF con transaccion propia o SAVEPOINT del llamador.
   - Cuenta y rol validados por nombre de rol, con UPDLOCK/HOLDLOCK.
   - Orden de bloqueo del negocio: cuenta -> propiedad -> asignacion.
   - Mensajes sin tildes en el SP (el Manager los traduce en C#).
   - Auditoria con Accion en PascalCase y valores en JSON.
   - Resultado por parametros OUTPUT y @MostrarResultado.

   Ciclo de vida:
     Cola = Propiedad 'PendienteEvaluacion' sin asignacion activa.
     Tomar (ingeniero)  -> Voluntaria / Aceptada                Propiedad: Asignada
     Asignar (admin)    -> Administrativa / PendienteAceptacion  Propiedad: Asignada
     Aceptar            -> Aceptada
     Declinar           -> Declinada + MotivoCierre              Propiedad: PendienteEvaluacion
     Reasignar (admin)  -> actual Cancelada + nueva Administrativa  Propiedad: Asignada
                           (se permite tambien con la visita iniciada, PBI 129)
     (Inicio de visita: Aceptada -> EnVisita, Propiedad: EnEvaluacion; evento distinto de tomar la finca)

   Errores 51701 a 51715 (la declaracion usa 516xx):
     51701 cuenta de ingeniero      51709 asignacion no pendiente
     51702 cuenta de administrador  51710 falta motivo al declinar
     51703 propiedad inexistente    51711 asignacion no reasignable
     51704 propiedad no disponible  51712 mismo ingeniero
     51705 asignacion activa (2601) 51713 falta motivo al reasignar
     51706 fecha programada pasada  51714 parametros requeridos
     51707 asignacion inexistente   51715 transaccion del llamador
     51708 asignacion de otra cuenta
   Las fechas se guardan en UTC, igual que el resto de la base.
   ===================================================================== */

/* ---------------------------------------------------------------------
   #68 Cola de evaluacion (ingeniero y administrador; el rol lo valida el API)
   --------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE dbo.SP_OBTENER_COLA_EVALUACION
    @Provincia NVARCHAR(100) = NULL,
    @Canton    NVARCHAR(100) = NULL,
    @Distrito  NVARCHAR(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT  p.Id AS IdPropiedad, p.Nombre, d.Id AS IdDeclaracion, d.NumeroEnvio,
            d.Provincia, d.Canton, d.Distrito, d.Hectareas,
            p.FechaRegistro, d.FechaEnvio, p.Estado,
            rp.NombreIngeniero AS RechazoIngeniero, rp.FechaRespuesta AS RechazoFecha, rp.MotivoCierre AS RechazoMotivo
    FROM dbo.Propiedad AS p
    CROSS APPLY (SELECT TOP (1) dd.Id, dd.NumeroEnvio, dd.Provincia, dd.Canton, dd.Distrito, dd.Hectareas, dd.FechaEnvio
                 FROM dbo.DeclaracionDueno AS dd
                 WHERE dd.IdPropiedad = p.Id
                 ORDER BY dd.NumeroEnvio DESC) AS d
    -- ultimo rechazo de la declaracion vigente (PBI 18, CA2)
    OUTER APPLY (SELECT TOP (1) ar.FechaRespuesta, ar.MotivoCierre, ci.Nombre AS NombreIngeniero
                 FROM dbo.AsignacionVisita AS ar
                 JOIN dbo.CuentaAcceso AS ci ON ci.Id = ar.IdCuentaIngeniero
                 WHERE ar.IdDeclaracion = d.Id AND ar.Estado = 'Declinada'
                 ORDER BY ar.FechaRespuesta DESC, ar.Id DESC) AS rp
    WHERE p.Estado = 'PendienteEvaluacion'
      AND p.FechaDesactivacion IS NULL
      AND NOT EXISTS (SELECT 1 FROM dbo.AsignacionVisita AS a
                      WHERE a.IdDeclaracion = d.Id
                        AND a.Estado IN ('PendienteAceptacion','Aceptada','EnVisita'))
      AND (@Provincia IS NULL OR d.Provincia = @Provincia)
      AND (@Canton    IS NULL OR d.Canton    = @Canton)
      AND (@Distrito  IS NULL OR d.Distrito  = @Distrito)
    ORDER BY d.FechaEnvio ASC;   -- primero en llegar, primero en atenderse
END;
GO

/* ---------------------------------------------------------------------
   #69 y #70 El ingeniero toma una propiedad de la cola
   --------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE dbo.SP_TOMAR_PROPIEDAD_COLA
    @IdPropiedad INT,
    @IdCuentaIngeniero INT,
    @IdAsignacionResultado INT = NULL OUTPUT,
    @MostrarResultado BIT = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT OFF;
    DECLARE @TranInicial INT = @@TRANCOUNT, @SavepointCreado BIT = 0;
    DECLARE @IdPropiedadLocal INT, @IdDeclaracion INT, @IdAsignacionLocal INT,
            @EstadoAnterior VARCHAR(30), @FechaDesactivacion DATETIME2(3), @Ahora DATETIME2(3),
            @ValorAnterior NVARCHAR(MAX), @ValorNuevo NVARCHAR(MAX);
    SET @IdAsignacionResultado = NULL;
    BEGIN TRY
        IF XACT_STATE() = -1 THROW 51715, 'La transaccion del llamador debe revertirse antes de continuar.', 1;
        IF @IdPropiedad IS NULL OR @IdPropiedad <= 0 OR @IdCuentaIngeniero IS NULL OR @IdCuentaIngeniero <= 0
            THROW 51714, 'Se requieren la propiedad y la cuenta autenticada del ingeniero.', 1;

        IF @TranInicial = 0 BEGIN TRANSACTION;
        ELSE
        BEGIN
            SAVE TRANSACTION TomarPropiedadCola;
            SET @SavepointCreado = 1;
        END;

        IF NOT EXISTS
        (
            SELECT 1 FROM dbo.CuentaAcceso AS c WITH (UPDLOCK,HOLDLOCK)
            JOIN dbo.Rol AS r WITH (HOLDLOCK) ON r.Id = c.IdRol
            WHERE c.Id = @IdCuentaIngeniero AND c.Estado = 'Activa' AND r.Nombre = N'IngenieroForestal'
        ) THROW 51701, 'Se requiere una cuenta Activa con rol IngenieroForestal.', 1;

        SELECT @IdPropiedadLocal = Id, @EstadoAnterior = Estado, @FechaDesactivacion = FechaDesactivacion
        FROM dbo.Propiedad WITH (UPDLOCK,HOLDLOCK) WHERE Id = @IdPropiedad;
        IF @IdPropiedadLocal IS NULL OR @FechaDesactivacion IS NOT NULL
            THROW 51703, 'La propiedad no existe o esta desactivada.', 1;
        IF @EstadoAnterior <> 'PendienteEvaluacion'
            THROW 51704, 'La propiedad ya no esta disponible en la cola.', 1;

        SELECT TOP (1) @IdDeclaracion = Id
        FROM dbo.DeclaracionDueno WITH (HOLDLOCK)
        WHERE IdPropiedad = @IdPropiedad ORDER BY NumeroEnvio DESC;
        IF @IdDeclaracion IS NULL
            THROW 51703, 'La propiedad no tiene una declaracion enviada.', 1;

        SET @Ahora = SYSUTCDATETIME();
        INSERT dbo.AsignacionVisita (IdDeclaracion,IdCuentaIngeniero,IdCuentaAdministrador,TipoAsignacion,Estado,FechaAsignacion,FechaRespuesta)
            VALUES (@IdDeclaracion,@IdCuentaIngeniero,NULL,'Voluntaria','Aceptada',@Ahora,@Ahora);
        SET @IdAsignacionLocal = CONVERT(INT,SCOPE_IDENTITY());
        UPDATE dbo.Propiedad SET Estado = 'Asignada' WHERE Id = @IdPropiedad;

        SELECT @ValorAnterior = (SELECT @IdPropiedad AS IdPropiedad, @EstadoAnterior AS Estado FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
        SELECT @ValorNuevo = (SELECT a.*, 'Asignada' AS EstadoPropiedad FROM dbo.AsignacionVisita AS a
                              WHERE a.Id = @IdAsignacionLocal FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
        INSERT dbo.RegistroAuditoria (IdCuentaAcceso,Accion,TipoEntidadAfectada,IdentificadorAfectado,ValorAnterior,ValorNuevo,FechaHora)
            VALUES (@IdCuentaIngeniero,N'TomarPropiedadCola',N'AsignacionVisita',@IdAsignacionLocal,@ValorAnterior,@ValorNuevo,@Ahora);

        IF @TranInicial = 0 COMMIT TRANSACTION;
        SET @IdAsignacionResultado = @IdAsignacionLocal;
        IF @MostrarResultado = 1
            SELECT @IdAsignacionLocal AS IdAsignacion, @IdPropiedad AS IdPropiedad, 'Aceptada' AS Estado, 'Asignada' AS EstadoPropiedad;
    END TRY
    BEGIN CATCH
        IF @TranInicial = 0 AND XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        ELSE IF @SavepointCreado = 1 AND XACT_STATE() = 1 ROLLBACK TRANSACTION TomarPropiedadCola;
        SET @IdAsignacionResultado = NULL;
        IF ERROR_NUMBER() IN (2601,2627)
            THROW 51705, 'La propiedad ya tiene una asignacion activa.', 1;
        THROW;
    END CATCH;
END;
GO

/* ---------------------------------------------------------------------
   #72 El administrador asigna una propiedad a un ingeniero
   --------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE dbo.SP_ASIGNAR_PROPIEDAD_INGENIERO
    @IdPropiedad INT,
    @IdCuentaIngeniero INT,
    @IdCuentaAdministrador INT,
    @FechaVisitaProgramada DATETIME2(3) = NULL,
    @IdAsignacionResultado INT = NULL OUTPUT,
    @MostrarResultado BIT = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT OFF;
    DECLARE @TranInicial INT = @@TRANCOUNT, @SavepointCreado BIT = 0;
    DECLARE @IdPropiedadLocal INT, @IdDeclaracion INT, @IdAsignacionLocal INT,
            @EstadoAnterior VARCHAR(30), @FechaDesactivacion DATETIME2(3), @Ahora DATETIME2(3),
            @ValorAnterior NVARCHAR(MAX), @ValorNuevo NVARCHAR(MAX);
    SET @IdAsignacionResultado = NULL;
    BEGIN TRY
        IF XACT_STATE() = -1 THROW 51715, 'La transaccion del llamador debe revertirse antes de continuar.', 1;
        IF @IdPropiedad IS NULL OR @IdPropiedad <= 0 OR @IdCuentaIngeniero IS NULL OR @IdCuentaIngeniero <= 0
           OR @IdCuentaAdministrador IS NULL OR @IdCuentaAdministrador <= 0
            THROW 51714, 'Se requieren la propiedad, el ingeniero y la cuenta autenticada del administrador.', 1;
        SET @Ahora = SYSUTCDATETIME();
        IF @FechaVisitaProgramada IS NOT NULL AND @FechaVisitaProgramada < @Ahora
            THROW 51706, 'La fecha de visita programada no puede ser anterior a la fecha actual.', 1;

        IF @TranInicial = 0 BEGIN TRANSACTION;
        ELSE
        BEGIN
            SAVE TRANSACTION AsignarPropiedadIngeniero;
            SET @SavepointCreado = 1;
        END;

        IF NOT EXISTS
        (
            SELECT 1 FROM dbo.CuentaAcceso AS c WITH (UPDLOCK,HOLDLOCK)
            JOIN dbo.Rol AS r WITH (HOLDLOCK) ON r.Id = c.IdRol
            WHERE c.Id = @IdCuentaAdministrador AND c.Estado = 'Activa' AND r.Nombre = N'Administrador'
        ) THROW 51702, 'Se requiere una cuenta Activa con rol Administrador.', 1;
        IF NOT EXISTS
        (
            SELECT 1 FROM dbo.CuentaAcceso AS c WITH (UPDLOCK,HOLDLOCK)
            JOIN dbo.Rol AS r WITH (HOLDLOCK) ON r.Id = c.IdRol
            WHERE c.Id = @IdCuentaIngeniero AND c.Estado = 'Activa' AND r.Nombre = N'IngenieroForestal'
        ) THROW 51701, 'El ingeniero seleccionado debe tener una cuenta Activa con rol IngenieroForestal.', 1;

        SELECT @IdPropiedadLocal = Id, @EstadoAnterior = Estado, @FechaDesactivacion = FechaDesactivacion
        FROM dbo.Propiedad WITH (UPDLOCK,HOLDLOCK) WHERE Id = @IdPropiedad;
        IF @IdPropiedadLocal IS NULL OR @FechaDesactivacion IS NOT NULL
            THROW 51703, 'La propiedad no existe o esta desactivada.', 1;
        IF @EstadoAnterior <> 'PendienteEvaluacion'
            THROW 51704, 'La propiedad ya no esta disponible en la cola.', 1;

        SELECT TOP (1) @IdDeclaracion = Id
        FROM dbo.DeclaracionDueno WITH (HOLDLOCK)
        WHERE IdPropiedad = @IdPropiedad ORDER BY NumeroEnvio DESC;
        IF @IdDeclaracion IS NULL
            THROW 51703, 'La propiedad no tiene una declaracion enviada.', 1;

        INSERT dbo.AsignacionVisita (IdDeclaracion,IdCuentaIngeniero,IdCuentaAdministrador,TipoAsignacion,Estado,FechaAsignacion,FechaVisitaProgramada)
            VALUES (@IdDeclaracion,@IdCuentaIngeniero,@IdCuentaAdministrador,'Administrativa','PendienteAceptacion',@Ahora,@FechaVisitaProgramada);
        SET @IdAsignacionLocal = CONVERT(INT,SCOPE_IDENTITY());
        UPDATE dbo.Propiedad SET Estado = 'Asignada' WHERE Id = @IdPropiedad;

        SELECT @ValorAnterior = (SELECT @IdPropiedad AS IdPropiedad, @EstadoAnterior AS Estado FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
        SELECT @ValorNuevo = (SELECT a.*, 'Asignada' AS EstadoPropiedad FROM dbo.AsignacionVisita AS a
                              WHERE a.Id = @IdAsignacionLocal FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
        INSERT dbo.RegistroAuditoria (IdCuentaAcceso,Accion,TipoEntidadAfectada,IdentificadorAfectado,ValorAnterior,ValorNuevo,FechaHora)
            VALUES (@IdCuentaAdministrador,N'AsignarPropiedadIngeniero',N'AsignacionVisita',@IdAsignacionLocal,@ValorAnterior,@ValorNuevo,@Ahora);

        IF @TranInicial = 0 COMMIT TRANSACTION;
        SET @IdAsignacionResultado = @IdAsignacionLocal;
        IF @MostrarResultado = 1
            SELECT @IdAsignacionLocal AS IdAsignacion, @IdPropiedad AS IdPropiedad, 'PendienteAceptacion' AS Estado, 'Asignada' AS EstadoPropiedad;
    END TRY
    BEGIN CATCH
        IF @TranInicial = 0 AND XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        ELSE IF @SavepointCreado = 1 AND XACT_STATE() = 1 ROLLBACK TRANSACTION AsignarPropiedadIngeniero;
        SET @IdAsignacionResultado = NULL;
        IF ERROR_NUMBER() IN (2601,2627)
            THROW 51705, 'La propiedad ya tiene una asignacion activa.', 1;
        THROW;
    END CATCH;
END;
GO

/* ---------------------------------------------------------------------
   #72 Asignaciones del ingeniero (Mis visitas)
   --------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE dbo.SP_OBTENER_ASIGNACIONES_INGENIERO
    @IdCuentaIngeniero INT,
    @SoloActivas BIT = 1
AS
BEGIN
    SET NOCOUNT ON;

    SELECT  a.Id AS IdAsignacion, a.TipoAsignacion, a.Estado,
            a.FechaAsignacion, a.FechaRespuesta, a.FechaVisitaProgramada, a.FechaVisitaReal, a.MotivoCierre,
            p.Id AS IdPropiedad, p.Nombre, p.Estado AS EstadoPropiedad,
            d.Id AS IdDeclaracion, d.NumeroEnvio, d.FechaEnvio, d.Provincia, d.Canton, d.Distrito, d.Hectareas,
            adm.Nombre AS NombreAdministrador
    FROM dbo.AsignacionVisita AS a
    JOIN dbo.DeclaracionDueno AS d ON d.Id = a.IdDeclaracion
    JOIN dbo.Propiedad AS p        ON p.Id = d.IdPropiedad
    LEFT JOIN dbo.CuentaAcceso AS adm ON adm.Id = a.IdCuentaAdministrador
    WHERE a.IdCuentaIngeniero = @IdCuentaIngeniero
      AND (@SoloActivas = 0 OR a.Estado IN ('PendienteAceptacion','Aceptada','EnVisita'))
    ORDER BY a.FechaAsignacion DESC;
END;
GO

/* ---------------------------------------------------------------------
   #73 y #74 El ingeniero acepta o declina una asignacion administrativa
   --------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE dbo.SP_RESPONDER_ASIGNACION
    @IdAsignacion INT,
    @IdCuentaIngeniero INT,
    @Acepta BIT,
    @Motivo NVARCHAR(MAX) = NULL,
    @MostrarResultado BIT = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT OFF;
    DECLARE @TranInicial INT = @@TRANCOUNT, @SavepointCreado BIT = 0;
    DECLARE @IdPropiedad INT, @EstadoPropiedad VARCHAR(30), @EstadoAnterior VARCHAR(25), @IdIngeniero INT,
            @Ahora DATETIME2(3), @ValorAnterior NVARCHAR(MAX), @ValorNuevo NVARCHAR(MAX);
    BEGIN TRY
        IF XACT_STATE() = -1 THROW 51715, 'La transaccion del llamador debe revertirse antes de continuar.', 1;
        IF @IdAsignacion IS NULL OR @IdAsignacion <= 0 OR @IdCuentaIngeniero IS NULL OR @IdCuentaIngeniero <= 0 OR @Acepta IS NULL
            THROW 51714, 'Se requieren la asignacion, la respuesta y la cuenta autenticada del ingeniero.', 1;
        SET @Motivo = NULLIF(LTRIM(RTRIM(@Motivo)),N'');
        IF @Acepta = 0 AND (@Motivo IS NULL OR DATALENGTH(@Motivo) > 1000)
            THROW 51710, 'Indique el motivo por el que declina la asignacion (maximo 500 caracteres).', 1;

        IF @TranInicial = 0 BEGIN TRANSACTION;
        ELSE
        BEGIN
            SAVE TRANSACTION ResponderAsignacion;
            SET @SavepointCreado = 1;
        END;

        IF NOT EXISTS
        (
            SELECT 1 FROM dbo.CuentaAcceso AS c WITH (UPDLOCK,HOLDLOCK)
            JOIN dbo.Rol AS r WITH (HOLDLOCK) ON r.Id = c.IdRol
            WHERE c.Id = @IdCuentaIngeniero AND c.Estado = 'Activa' AND r.Nombre = N'IngenieroForestal'
        ) THROW 51701, 'Se requiere una cuenta Activa con rol IngenieroForestal.', 1;

        -- orden de bloqueo: propiedad antes que asignacion
        SELECT @IdPropiedad = d.IdPropiedad
        FROM dbo.AsignacionVisita AS a JOIN dbo.DeclaracionDueno AS d ON d.Id = a.IdDeclaracion
        WHERE a.Id = @IdAsignacion;
        IF @IdPropiedad IS NULL
            THROW 51707, 'La asignacion no existe.', 1;
        SELECT @EstadoPropiedad = Estado FROM dbo.Propiedad WITH (UPDLOCK,HOLDLOCK) WHERE Id = @IdPropiedad;
        SELECT @EstadoAnterior = Estado, @IdIngeniero = IdCuentaIngeniero
        FROM dbo.AsignacionVisita WITH (UPDLOCK,HOLDLOCK) WHERE Id = @IdAsignacion;

        IF @IdIngeniero <> @IdCuentaIngeniero
            THROW 51708, 'La asignacion no pertenece a esta cuenta.', 1;
        IF @EstadoAnterior <> 'PendienteAceptacion'
            THROW 51709, 'Solo puede responder una asignacion PendienteAceptacion.', 1;

        SELECT @ValorAnterior = (SELECT a.*, @EstadoPropiedad AS EstadoPropiedad FROM dbo.AsignacionVisita AS a
                                 WHERE a.Id = @IdAsignacion FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
        SET @Ahora = SYSUTCDATETIME();
        IF @Acepta = 1
            UPDATE dbo.AsignacionVisita SET Estado = 'Aceptada', FechaRespuesta = @Ahora WHERE Id = @IdAsignacion;
        ELSE
        BEGIN
            UPDATE dbo.AsignacionVisita SET Estado = 'Declinada', FechaRespuesta = @Ahora, MotivoCierre = @Motivo
            WHERE Id = @IdAsignacion;
            -- la propiedad vuelve a la cola
            UPDATE dbo.Propiedad SET Estado = 'PendienteEvaluacion' WHERE Id = @IdPropiedad AND Estado = 'Asignada';
        END;

        SELECT @ValorNuevo = (SELECT a.*, p.Estado AS EstadoPropiedad
                              FROM dbo.AsignacionVisita AS a CROSS JOIN dbo.Propiedad AS p
                              WHERE a.Id = @IdAsignacion AND p.Id = @IdPropiedad FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
        INSERT dbo.RegistroAuditoria (IdCuentaAcceso,Accion,TipoEntidadAfectada,IdentificadorAfectado,ValorAnterior,ValorNuevo,FechaHora)
            VALUES (@IdCuentaIngeniero,CASE WHEN @Acepta = 1 THEN N'AceptarAsignacion' ELSE N'DeclinarAsignacion' END,
                    N'AsignacionVisita',@IdAsignacion,@ValorAnterior,@ValorNuevo,@Ahora);

        IF @TranInicial = 0 COMMIT TRANSACTION;
        IF @MostrarResultado = 1
            SELECT @IdAsignacion AS IdAsignacion,
                   CASE WHEN @Acepta = 1 THEN 'Aceptada' ELSE 'Declinada' END AS Estado,
                   CASE WHEN @Acepta = 1 THEN @EstadoPropiedad ELSE 'PendienteEvaluacion' END AS EstadoPropiedad;
    END TRY
    BEGIN CATCH
        IF @TranInicial = 0 AND XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        ELSE IF @SavepointCreado = 1 AND XACT_STATE() = 1 ROLLBACK TRANSACTION ResponderAsignacion;
        THROW;
    END CATCH;
END;
GO

/* ---------------------------------------------------------------------
   #149 El administrador reasigna una propiedad a otro ingeniero
   --------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE dbo.SP_REASIGNAR_PROPIEDAD
    @IdAsignacion INT,
    @IdCuentaIngenieroNuevo INT,
    @IdCuentaAdministrador INT,
    @Motivo NVARCHAR(MAX),
    @FechaVisitaProgramada DATETIME2(3) = NULL,
    @IdAsignacionResultado INT = NULL OUTPUT,
    @MostrarResultado BIT = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT OFF;
    DECLARE @TranInicial INT = @@TRANCOUNT, @SavepointCreado BIT = 0;
    DECLARE @IdPropiedad INT, @IdDeclaracion INT, @EstadoAnterior VARCHAR(25), @IdIngenieroActual INT,
            @EstadoPropiedadAnterior VARCHAR(30), @IdAsignacionNueva INT, @Ahora DATETIME2(3), @ValorAnterior NVARCHAR(MAX), @ValorNuevo NVARCHAR(MAX);
    SET @IdAsignacionResultado = NULL;
    BEGIN TRY
        IF XACT_STATE() = -1 THROW 51715, 'La transaccion del llamador debe revertirse antes de continuar.', 1;
        IF @IdAsignacion IS NULL OR @IdAsignacion <= 0 OR @IdCuentaIngenieroNuevo IS NULL OR @IdCuentaIngenieroNuevo <= 0
           OR @IdCuentaAdministrador IS NULL OR @IdCuentaAdministrador <= 0
            THROW 51714, 'Se requieren la asignacion, el nuevo ingeniero y la cuenta autenticada del administrador.', 1;
        SET @Motivo = NULLIF(LTRIM(RTRIM(@Motivo)),N'');
        IF @Motivo IS NULL OR DATALENGTH(@Motivo) > 1000
            THROW 51713, 'Indique el motivo de la reasignacion (maximo 500 caracteres).', 1;
        SET @Ahora = SYSUTCDATETIME();
        IF @FechaVisitaProgramada IS NOT NULL AND @FechaVisitaProgramada < @Ahora
            THROW 51706, 'La fecha de visita programada no puede ser anterior a la fecha actual.', 1;

        IF @TranInicial = 0 BEGIN TRANSACTION;
        ELSE
        BEGIN
            SAVE TRANSACTION ReasignarPropiedad;
            SET @SavepointCreado = 1;
        END;

        IF NOT EXISTS
        (
            SELECT 1 FROM dbo.CuentaAcceso AS c WITH (UPDLOCK,HOLDLOCK)
            JOIN dbo.Rol AS r WITH (HOLDLOCK) ON r.Id = c.IdRol
            WHERE c.Id = @IdCuentaAdministrador AND c.Estado = 'Activa' AND r.Nombre = N'Administrador'
        ) THROW 51702, 'Se requiere una cuenta Activa con rol Administrador.', 1;
        IF NOT EXISTS
        (
            SELECT 1 FROM dbo.CuentaAcceso AS c WITH (UPDLOCK,HOLDLOCK)
            JOIN dbo.Rol AS r WITH (HOLDLOCK) ON r.Id = c.IdRol
            WHERE c.Id = @IdCuentaIngenieroNuevo AND c.Estado = 'Activa' AND r.Nombre = N'IngenieroForestal'
        ) THROW 51701, 'El ingeniero seleccionado debe tener una cuenta Activa con rol IngenieroForestal.', 1;

        SELECT @IdPropiedad = d.IdPropiedad
        FROM dbo.AsignacionVisita AS a JOIN dbo.DeclaracionDueno AS d ON d.Id = a.IdDeclaracion
        WHERE a.Id = @IdAsignacion;
        IF @IdPropiedad IS NULL
            THROW 51707, 'La asignacion no existe.', 1;
        SELECT @EstadoPropiedadAnterior = Estado FROM dbo.Propiedad WITH (UPDLOCK,HOLDLOCK) WHERE Id = @IdPropiedad;
        SELECT @EstadoAnterior = Estado, @IdIngenieroActual = IdCuentaIngeniero, @IdDeclaracion = IdDeclaracion
        FROM dbo.AsignacionVisita WITH (UPDLOCK,HOLDLOCK) WHERE Id = @IdAsignacion;

        IF @EstadoAnterior NOT IN ('PendienteAceptacion','Aceptada','EnVisita')
           -- un borrador de la version tecnica no impide reasignar; una decision registrada si
           OR EXISTS (SELECT 1 FROM dbo.VersionTecnica WITH (HOLDLOCK) WHERE IdAsignacion = @IdAsignacion AND Resultado IS NOT NULL)
            THROW 51711, 'Solo se puede reasignar una asignacion activa que aun no tenga una decision registrada.', 1;
        IF @IdIngenieroActual = @IdCuentaIngenieroNuevo
            THROW 51712, 'Seleccione un ingeniero distinto al actual.', 1;

        SELECT @ValorAnterior = (SELECT a.*, @EstadoPropiedadAnterior AS EstadoPropiedad FROM dbo.AsignacionVisita AS a
                                 WHERE a.Id = @IdAsignacion FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
        -- primero se cancela la actual para liberar el indice de asignacion activa
        UPDATE dbo.AsignacionVisita SET Estado = 'Cancelada', MotivoCierre = @Motivo WHERE Id = @IdAsignacion;
        INSERT dbo.AsignacionVisita (IdDeclaracion,IdCuentaIngeniero,IdCuentaAdministrador,TipoAsignacion,Estado,FechaAsignacion,FechaVisitaProgramada)
            VALUES (@IdDeclaracion,@IdCuentaIngenieroNuevo,@IdCuentaAdministrador,'Administrativa','PendienteAceptacion',@Ahora,@FechaVisitaProgramada);
        SET @IdAsignacionNueva = CONVERT(INT,SCOPE_IDENTITY());
        -- si la visita ya habia iniciado, la propiedad vuelve a Asignada hasta que el nuevo ingeniero la inicie
        UPDATE dbo.Propiedad SET Estado = 'Asignada' WHERE Id = @IdPropiedad AND Estado = 'EnEvaluacion';

        SELECT @ValorNuevo =
        (
            SELECT JSON_QUERY((SELECT a.* FROM dbo.AsignacionVisita AS a WHERE a.Id = @IdAsignacion FOR JSON PATH,WITHOUT_ARRAY_WRAPPER)) AS AsignacionCancelada,
                   JSON_QUERY((SELECT a.* FROM dbo.AsignacionVisita AS a WHERE a.Id = @IdAsignacionNueva FOR JSON PATH,WITHOUT_ARRAY_WRAPPER)) AS AsignacionNueva
            FOR JSON PATH,WITHOUT_ARRAY_WRAPPER
        );
        INSERT dbo.RegistroAuditoria (IdCuentaAcceso,Accion,TipoEntidadAfectada,IdentificadorAfectado,ValorAnterior,ValorNuevo,FechaHora)
            VALUES (@IdCuentaAdministrador,N'ReasignarPropiedad',N'AsignacionVisita',@IdAsignacionNueva,@ValorAnterior,@ValorNuevo,@Ahora);

        IF @TranInicial = 0 COMMIT TRANSACTION;
        SET @IdAsignacionResultado = @IdAsignacionNueva;
        IF @MostrarResultado = 1
            SELECT @IdAsignacionNueva AS IdAsignacion, @IdAsignacion AS IdAsignacionCancelada, @IdPropiedad AS IdPropiedad,
                   'PendienteAceptacion' AS Estado, 'Asignada' AS EstadoPropiedad;
    END TRY
    BEGIN CATCH
        IF @TranInicial = 0 AND XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        ELSE IF @SavepointCreado = 1 AND XACT_STATE() = 1 ROLLBACK TRANSACTION ReasignarPropiedad;
        SET @IdAsignacionResultado = NULL;
        IF ERROR_NUMBER() IN (2601,2627)
            THROW 51705, 'La propiedad ya tiene una asignacion activa.', 1;
        THROW;
    END CATCH;
END;
GO

/* ---------------------------------------------------------------------
   #72 y #149 Ingenieros activos para la lista del administrador
   --------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE dbo.SP_OBTENER_INGENIEROS_ACTIVOS
AS
BEGIN
    SET NOCOUNT ON;

    SELECT  c.Id AS IdCuenta, c.Nombre, c.Correo,
            (SELECT COUNT(*) FROM dbo.AsignacionVisita AS a
             WHERE a.IdCuentaIngeniero = c.Id
               AND a.Estado IN ('PendienteAceptacion','Aceptada','EnVisita')) AS AsignacionesActivas
    FROM dbo.CuentaAcceso AS c
    JOIN dbo.Rol AS r ON r.Id = c.IdRol
    WHERE r.Nombre = N'IngenieroForestal' AND c.Estado = 'Activa'
    ORDER BY c.Nombre;
END;
GO

/* ---------------------------------------------------------------------
   #149 Asignaciones activas de todos los ingenieros (pantalla Visitas del
   administrador: pestañas Asignadas y En evaluacion, PBI 129 CA3)
   --------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE dbo.SP_OBTENER_ASIGNACIONES_ACTIVAS
AS
BEGIN
    SET NOCOUNT ON;

    SELECT  a.Id AS IdAsignacion, a.TipoAsignacion, a.Estado,
            a.FechaAsignacion, a.FechaRespuesta, a.FechaVisitaProgramada,
            DATEDIFF(DAY, a.FechaAsignacion, SYSUTCDATETIME()) AS DiasTranscurridos,
            p.Id AS IdPropiedad, p.Nombre, p.Estado AS EstadoPropiedad,
            d.Id AS IdDeclaracion, d.Provincia, d.Canton, d.Distrito, d.Hectareas,
            a.IdCuentaIngeniero, ci.Nombre AS NombreIngeniero,
            adm.Nombre AS NombreAdministrador
    FROM dbo.AsignacionVisita AS a
    JOIN dbo.DeclaracionDueno AS d ON d.Id = a.IdDeclaracion
    JOIN dbo.Propiedad AS p        ON p.Id = d.IdPropiedad
    JOIN dbo.CuentaAcceso AS ci    ON ci.Id = a.IdCuentaIngeniero
    LEFT JOIN dbo.CuentaAcceso AS adm ON adm.Id = a.IdCuentaAdministrador
    WHERE a.Estado IN ('PendienteAceptacion','Aceptada','EnVisita')
    ORDER BY a.FechaAsignacion ASC;   -- las mas atrasadas primero
END;
GO
