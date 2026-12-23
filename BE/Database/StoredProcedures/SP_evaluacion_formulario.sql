/* =====================================================================
   Formulario de evaluacion tecnica (PBI 22)

     Obtener evaluacion -> lo declarado por el propietario y el borrador
                           tecnico de una asignacion (si ya existe)
     Guardar formulario -> guarda la version tecnica con SP_GUARDAR_VERSION_TECNICA
                           y, en el primer guardado, inicia la evaluacion:
                             AsignacionVisita: Aceptada -> EnVisita (FechaVisitaReal)
                             Propiedad:        Asignada -> EnEvaluacion

   La decision (aprobar o rechazar) sigue en SP_REGISTRAR_RESOLUCION_EVALUACION.
   Requiere SP_version_tecnica.sql ya aplicado.

   Errores 52101 a 52104 (los de la version tecnica, 537xx, se propagan):
     52101 cuenta de ingeniero o administrador   52103 asignacion de otra cuenta
     52102 asignacion inexistente                52104 parametros requeridos
   Las fechas se guardan en UTC, igual que el resto de la base.
   ===================================================================== */

/* ---------------------------------------------------------------------
   Obtener la evaluacion de una asignacion
   El ingeniero solo ve sus asignaciones; el administrador ve cualquiera.
   --------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE dbo.SP_OBTENER_EVALUACION_ASIGNACION
    @IdAsignacion INT,
    @IdCuentaAcceso INT
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Rol NVARCHAR(100), @IdIngeniero INT;

    IF @IdAsignacion IS NULL OR @IdAsignacion <= 0 OR @IdCuentaAcceso IS NULL OR @IdCuentaAcceso <= 0
        THROW 52104, 'Se requieren la asignacion y la cuenta.', 1;

    SELECT @Rol = r.Nombre
    FROM dbo.CuentaAcceso AS c
    JOIN dbo.Rol AS r ON r.Id = c.IdRol
    WHERE c.Id = @IdCuentaAcceso AND c.Estado = 'Activa';
    IF @Rol IS NULL OR @Rol NOT IN (N'IngenieroForestal', N'Administrador')
        THROW 52101, 'Se requiere una cuenta Activa de ingeniero o administrador.', 1;

    SELECT @IdIngeniero = IdCuentaIngeniero FROM dbo.AsignacionVisita WHERE Id = @IdAsignacion;
    IF @IdIngeniero IS NULL
        THROW 52102, 'La asignacion no existe.', 1;
    IF @Rol = N'IngenieroForestal' AND @IdIngeniero <> @IdCuentaAcceso
        THROW 52103, 'La asignacion pertenece a otro ingeniero.', 1;

    SELECT a.Id AS IdAsignacion,
           a.Estado AS EstadoAsignacion,
           a.IdCuentaIngeniero,
           ci.Nombre AS NombreIngeniero,
           d.IdPropiedad,
           p.Nombre,
           p.Estado AS EstadoPropiedad,
           d.Provincia,
           d.Canton,
           d.Distrito,
           -- declarado por el propietario (no se modifica)
           d.Hectareas,
           d.PendienteDeclarada,
           d.TieneRiosQuebradas,
           d.CantidadNacientes,
           d.TipoVegetacion,
           d.VegetacionOtra,
           d.UsoSuelo,
           -- version tecnica de esta asignacion (NULL si todavia no se guarda)
           v.Id AS IdVersionTecnica,
           v.HectareasValidadas,
           v.PendienteValidada,
           v.TieneRiosQuebradasValidado,
           v.CantidadNacientesValidada,
           v.TipoVegetacionValidada,
           v.VegetacionOtraValidada,
           v.UsoSueloValidado,
           v.TieneDiscrepancias,
           v.Observaciones,
           v.Resultado,
           v.MotivoRechazo,
           v.FechaEvaluacion
    FROM dbo.AsignacionVisita AS a
    JOIN dbo.CuentaAcceso AS ci ON ci.Id = a.IdCuentaIngeniero
    JOIN dbo.DeclaracionDueno AS d ON d.Id = a.IdDeclaracion
    JOIN dbo.Propiedad AS p ON p.Id = d.IdPropiedad
    LEFT JOIN dbo.VersionTecnica AS v ON v.IdAsignacion = a.Id
    WHERE a.Id = @IdAsignacion;
END;
GO

/* ---------------------------------------------------------------------
   Guardar el formulario e iniciar la evaluacion en el primer guardado
   Devuelve la misma fila que SP_GUARDAR_VERSION_TECNICA.
   --------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE dbo.SP_GUARDAR_EVALUACION_FORMULARIO
    @IdCuentaIngeniero INT,
    @IdAsignacion INT,
    @HectareasValidadas DECIMAL(38,18),
    @PendienteValidada NVARCHAR(MAX),
    @TieneRiosQuebradasValidado BIT,
    @CantidadNacientesValidada INT,
    @TipoVegetacionValidada NVARCHAR(MAX),
    @VegetacionOtraValidada NVARCHAR(MAX) = NULL,
    @UsoSueloValidado NVARCHAR(MAX),
    @Observaciones NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @TranInicial INT = @@TRANCOUNT;
    DECLARE @IdPropiedad INT, @IdDeclaracion INT, @EstadoAnterior VARCHAR(30), @EstadoPropiedadAnterior VARCHAR(30),
            @Ahora DATETIME2(3), @ValorAnterior NVARCHAR(MAX), @ValorNuevo NVARCHAR(MAX);

    -- el formulario siempre envia todos los campos (PBI 22 CA2)
    -- se valida antes de XACT_ABORT para no anular la transaccion del llamador
    IF @IdCuentaIngeniero IS NULL OR @IdCuentaIngeniero <= 0 OR @IdAsignacion IS NULL OR @IdAsignacion <= 0
       OR @HectareasValidadas IS NULL OR @PendienteValidada IS NULL OR @TieneRiosQuebradasValidado IS NULL
       OR @CantidadNacientesValidada IS NULL OR @TipoVegetacionValidada IS NULL OR @UsoSueloValidado IS NULL
        THROW 52104, 'Complete todos los campos de la evaluacion.', 1;

    -- igual que SP_GUARDAR_VERSION_TECNICA
    SET XACT_ABORT ON;
    BEGIN TRY
        IF @TranInicial = 0 BEGIN TRANSACTION;
        ELSE SAVE TRANSACTION EvaluacionFormulario;

        -- valida la cuenta, la asignacion, los estados y los datos; bloquea propiedad, asignacion y version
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

        SELECT @IdDeclaracion = a.IdDeclaracion, @IdPropiedad = d.IdPropiedad,
               @EstadoAnterior = a.Estado, @EstadoPropiedadAnterior = p.Estado
        FROM dbo.AsignacionVisita AS a
        JOIN dbo.DeclaracionDueno AS d ON d.Id = a.IdDeclaracion
        JOIN dbo.Propiedad AS p ON p.Id = d.IdPropiedad
        WHERE a.Id = @IdAsignacion;

        -- primer guardado: la visita y la finca quedan en evaluacion
        IF @EstadoAnterior = 'Aceptada' OR @EstadoPropiedadAnterior = 'Asignada'
        BEGIN
            SET @Ahora = SYSUTCDATETIME();
            UPDATE dbo.AsignacionVisita
            SET Estado = 'EnVisita', FechaVisitaReal = COALESCE(FechaVisitaReal, @Ahora)
            WHERE Id = @IdAsignacion AND Estado = 'Aceptada';
            UPDATE dbo.Propiedad SET Estado = 'EnEvaluacion' WHERE Id = @IdPropiedad AND Estado = 'Asignada';

            SET @ValorAnterior = (SELECT @EstadoAnterior AS EstadoAsignacion, @EstadoPropiedadAnterior AS EstadoPropiedad
                                  FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
            SET @ValorNuevo = (SELECT a.Estado AS EstadoAsignacion, p.Estado AS EstadoPropiedad
                               FROM dbo.AsignacionVisita AS a
                               JOIN dbo.DeclaracionDueno AS d ON d.Id = a.IdDeclaracion
                               JOIN dbo.Propiedad AS p ON p.Id = d.IdPropiedad
                               WHERE a.Id = @IdAsignacion FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
            INSERT dbo.RegistroAuditoria (IdCuentaAcceso,Accion,TipoEntidadAfectada,IdentificadorAfectado,ValorAnterior,ValorNuevo,FechaHora)
                VALUES (@IdCuentaIngeniero,N'IniciarEvaluacion',N'AsignacionVisita',@IdAsignacion,@ValorAnterior,@ValorNuevo,@Ahora);
        END;

        IF @TranInicial = 0 COMMIT TRANSACTION;

        SELECT v.*, @IdDeclaracion AS IdDeclaracion, @IdPropiedad AS IdPropiedad
        FROM dbo.VersionTecnica AS v WHERE v.IdAsignacion = @IdAsignacion;
    END TRY
    BEGIN CATCH
        IF @TranInicial = 0 AND XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        ELSE IF @TranInicial > 0 AND XACT_STATE() = 1 ROLLBACK TRANSACTION EvaluacionFormulario;
        THROW;
    END CATCH;
END;
GO
