-- task 90: fotografías de la evaluación técnica
-- usa las tablas Evidencia, VersionTecnica, AsignacionVisita, DeclaracionDueno, Propiedad y RegistroAuditoria, no cambia tablas
-- errores propios del 51811 al 51815

-- guarda las fotos mientras la evaluación está abierta y devuelve todas las fotos que tiene
-- la versión técnica la crea SP_GUARDAR_VERSION_TECNICA antes de la decisión
CREATE OR ALTER PROCEDURE dbo.SP_REGISTRAR_EVIDENCIAS_EVALUACION
    @IdVersionTecnica  INT,
    @IdCuentaIngeniero INT,
    @FotosJson         NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @IdIngeniero INT;
    DECLARE @Resultado VARCHAR(15);
    DECLARE @EstadoVisita VARCHAR(30);
    DECLARE @FotosActuales INT;
    DECLARE @FotosNuevas INT;

    BEGIN TRANSACTION;

        -- bloquea la evaluación para que dos cargas a la vez no pasen de 10 fotos ni entren junto con la decisión
        SELECT @IdIngeniero = a.IdCuentaIngeniero, @Resultado = v.Resultado, @EstadoVisita = a.Estado
        FROM dbo.VersionTecnica v WITH (UPDLOCK, HOLDLOCK)
        INNER JOIN dbo.AsignacionVisita a ON a.Id = v.IdAsignacion
        WHERE v.Id = @IdVersionTecnica;

        IF @IdIngeniero IS NULL
            THROW 51811, 'La evaluación no existe.', 1;

        IF @IdIngeniero <> @IdCuentaIngeniero
            THROW 51812, 'Esta evaluación pertenece a otro ingeniero.', 1;

        -- con la decisión registrada la evaluación queda cerrada
        IF @Resultado IS NOT NULL OR @EstadoVisita NOT IN ('Aceptada', 'EnVisita')
            THROW 51814, 'La evaluación ya tiene una decisión, no se pueden agregar fotografías.', 1;

        SELECT @FotosActuales = COUNT(*) FROM dbo.Evidencia WHERE IdVersionTecnica = @IdVersionTecnica;
        SELECT @FotosNuevas = COUNT(*) FROM OPENJSON(@FotosJson);

        IF @FotosActuales + @FotosNuevas > 10
            THROW 51813, 'Se permiten hasta 10 fotografías por evaluación.', 1;

        INSERT INTO dbo.Evidencia
            (IdVersionTecnica, TipoEvidencia, PublicIdCloudinary, UrlSegura, NombreArchivo, Formato, TamanoBytes, Observacion, FechaCarga)
        SELECT @IdVersionTecnica, 'Fotografia', f.PublicIdCloudinary, f.UrlSegura, f.NombreArchivo, f.Formato, f.TamanoBytes, f.Observacion, SYSUTCDATETIME()
        FROM OPENJSON(@FotosJson)
        WITH (
            PublicIdCloudinary NVARCHAR(500)  '$.PublicIdCloudinary',
            UrlSegura          NVARCHAR(2048) '$.UrlSegura',
            NombreArchivo      NVARCHAR(255)  '$.NombreArchivo',
            Formato            VARCHAR(20)    '$.Formato',
            TamanoBytes        BIGINT         '$.TamanoBytes',
            Observacion        NVARCHAR(1000) '$.Observacion'
        ) f;

        INSERT INTO dbo.RegistroAuditoria
            (IdCuentaAcceso, Accion, TipoEntidadAfectada, IdentificadorAfectado, ValorAnterior, ValorNuevo)
        VALUES
            (@IdCuentaIngeniero, N'RegistrarEvidenciasEvaluacion', N'VersionTecnica', @IdVersionTecnica,
             (SELECT @FotosActuales AS Fotos FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
             (SELECT @FotosActuales + @FotosNuevas AS Fotos FOR JSON PATH, WITHOUT_ARRAY_WRAPPER));

    COMMIT TRANSACTION;

    EXEC dbo.SP_OBTENER_EVIDENCIAS_EVALUACION @IdVersionTecnica, @IdCuentaIngeniero, 2;
END
GO

-- devuelve las fotos de una evaluación, de la más vieja a la más nueva
-- el administrador (rol 3) ve todas, el ingeniero (rol 2) las de sus visitas y el propietario (rol 1) las de sus fincas
CREATE OR ALTER PROCEDURE dbo.SP_OBTENER_EVIDENCIAS_EVALUACION
    @IdVersionTecnica INT,
    @IdCuenta         INT,
    @IdRol            INT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @IdIngeniero INT;
    DECLARE @IdDueno INT;

    SELECT @IdIngeniero = a.IdCuentaIngeniero, @IdDueno = p.IdCuentaDueno
    FROM dbo.VersionTecnica v
    INNER JOIN dbo.AsignacionVisita a ON a.Id = v.IdAsignacion
    INNER JOIN dbo.DeclaracionDueno d ON d.Id = a.IdDeclaracion
    INNER JOIN dbo.Propiedad p ON p.Id = d.IdPropiedad
    WHERE v.Id = @IdVersionTecnica;

    IF @IdIngeniero IS NULL
        THROW 51811, 'La evaluación no existe.', 1;

    IF @IdRol = 2 AND @IdIngeniero <> @IdCuenta
        THROW 51812, 'Esta evaluación pertenece a otro ingeniero.', 1;

    IF @IdRol = 1 AND @IdDueno <> @IdCuenta
        THROW 51815, 'Esta evaluación no pertenece a una finca de su cuenta.', 1;

    SELECT Id, IdVersionTecnica, PublicIdCloudinary, UrlSegura, NombreArchivo, Formato, TamanoBytes, Observacion, FechaCarga
    FROM dbo.Evidencia
    WHERE IdVersionTecnica = @IdVersionTecnica
    ORDER BY FechaCarga, Id;
END
GO
