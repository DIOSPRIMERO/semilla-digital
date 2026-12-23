SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO
CREATE OR ALTER PROCEDURE dbo.SP_ENVIAR_DECLARACION_PROPIEDAD
    @IdCuentaDueno INT,
    @Hectareas DECIMAL(12,4),
    @Latitud DECIMAL(9,6),
    @Longitud DECIMAL(9,6),
    @Direccion NVARCHAR(MAX),
    @Provincia NVARCHAR(MAX),
    @Canton NVARCHAR(MAX),
    @Distrito NVARCHAR(MAX),
    @PendienteDeclarada VARCHAR(MAX),
    @TieneRiosQuebradas BIT,
    @CantidadNacientes INT,
    @TipoVegetacion VARCHAR(MAX),
    @UsoSuelo NVARCHAR(MAX),
    @VegetacionOtra NVARCHAR(MAX) = NULL,
    @ComentarioDueno NVARCHAR(MAX) = NULL,
    @FotosJson NVARCHAR(MAX) = N'[]',
    @IdPropiedad INT = NULL,
    @IdPropiedadResultado INT = NULL OUTPUT,
    @IdDeclaracionResultado INT = NULL OUTPUT,
    @NumeroEnvioResultado INT = NULL OUTPUT,
    @MostrarResultado BIT = 1,
    @Nombre NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    -- Manejo explicito de transaccion propia o SAVEPOINT del llamador.
    -- OFF permite revertir errores recuperables al SAVEPOINT sin perder
    -- una transaccion externa. Si queda no confirmable, el llamador debe revertirla.
    SET XACT_ABORT OFF;
    DECLARE @TranInicial INT = @@TRANCOUNT, @SavepointCreado BIT = 0;
    DECLARE @IdPropiedadLocal INT, @IdDeclaracionLocal INT, @NumeroEnvio INT,
            @UltimoEnvio INT, @EstadoAnterior VARCHAR(30), @DuenoActual INT,
            @FechaDesactivacion DATETIME2(3), @Ahora DATETIME2(3),
            @ValorAnterior NVARCHAR(MAX), @ValorNuevo NVARCHAR(MAX);
    SELECT @IdPropiedadResultado = NULL, @IdDeclaracionResultado = NULL, @NumeroEnvioResultado = NULL;
    BEGIN TRY
        IF XACT_STATE() = -1 THROW 51615, 'La transaccion del llamador debe revertirse antes de enviar.', 1;
        IF @IdCuentaDueno IS NULL OR @IdCuentaDueno <= 0
            THROW 51601, 'Se requiere la cuenta autenticada del propietario.', 1;
        SET @Nombre = LTRIM(RTRIM(@Nombre));
        IF @Nombre IS NOT NULL AND (DATALENGTH(@Nombre) = 0 OR DATALENGTH(@Nombre) > 200)
            THROW 51605, 'El nombre de la finca debe tener entre 1 y 100 caracteres.', 1;
        IF @Hectareas IS NULL OR @Hectareas <= 0
            THROW 51602, 'Las hectareas deben ser mayores que cero.', 1;
        IF @Latitud IS NULL OR @Longitud IS NULL OR @Latitud NOT BETWEEN -90 AND 90 OR @Longitud NOT BETWEEN -180 AND 180
            THROW 51603, 'Las coordenadas son obligatorias y deben estar dentro de rango.', 1;
        IF @TieneRiosQuebradas IS NULL OR @CantidadNacientes IS NULL OR @CantidadNacientes < 0
            THROW 51604, 'Indique presencia de rios y una cantidad no negativa de nacientes.', 1;

        SELECT @Direccion = LTRIM(RTRIM(@Direccion)), @Provincia = LTRIM(RTRIM(@Provincia)),
               @Canton = LTRIM(RTRIM(@Canton)), @Distrito = LTRIM(RTRIM(@Distrito)),
               @PendienteDeclarada = LTRIM(RTRIM(@PendienteDeclarada)), @TipoVegetacion = LTRIM(RTRIM(@TipoVegetacion)),
               @UsoSuelo = LTRIM(RTRIM(@UsoSuelo)), @VegetacionOtra = NULLIF(LTRIM(RTRIM(@VegetacionOtra)),N''),
               @ComentarioDueno = NULLIF(LTRIM(RTRIM(@ComentarioDueno)),N'');
        IF NULLIF(@Direccion,N'') IS NULL OR DATALENGTH(@Direccion) > 600
           OR NULLIF(@Provincia,N'') IS NULL OR DATALENGTH(@Provincia) > 200
           OR NULLIF(@Canton,N'') IS NULL OR DATALENGTH(@Canton) > 200
           OR NULLIF(@Distrito,N'') IS NULL OR DATALENGTH(@Distrito) > 200
           OR NULLIF(@PendienteDeclarada,'') IS NULL OR DATALENGTH(@PendienteDeclarada) > 30
           OR NULLIF(@TipoVegetacion,'') IS NULL OR DATALENGTH(@TipoVegetacion) > 40
           OR NULLIF(@UsoSuelo,N'') IS NULL OR DATALENGTH(@UsoSuelo) > 200
           OR DATALENGTH(@VegetacionOtra) > 400 OR DATALENGTH(@ComentarioDueno) > 2000
            THROW 51605, 'Revise los textos obligatorios y sus longitudes segun el diccionario.', 1;

        IF @FotosJson IS NULL OR ISJSON(@FotosJson) <> 1
            THROW 51607, 'FotosJson debe ser un arreglo JSON; use [] cuando no haya fotos.', 1;
        WHILE LEFT(@FotosJson,1) IN (N' ',NCHAR(9),NCHAR(10),NCHAR(13))
            SET @FotosJson = SUBSTRING(@FotosJson,2,DATALENGTH(@FotosJson)/2);
        IF LEFT(@FotosJson,1) <> N'['
            THROW 51607, 'FotosJson debe ser un arreglo, no un objeto JSON.', 1;
        IF (SELECT COUNT(*) FROM OPENJSON(@FotosJson)) > 10
            THROW 51606, 'Se permiten hasta diez fotos por declaracion.', 1;
        IF EXISTS (SELECT 1 FROM OPENJSON(@FotosJson) WHERE [type] <> 5)
            THROW 51608, 'Cada foto debe ser un objeto con los cinco metadatos requeridos.', 1;
        -- Claves exactas, sin duplicadas ni campos omitidos; bytes debe ser numero JSON.
        IF EXISTS
        (
            SELECT 1 FROM OPENJSON(@FotosJson) AS f
            WHERE (SELECT COUNT(*) FROM OPENJSON(f.value)) <> 5
               OR EXISTS (SELECT 1 FROM OPENJSON(f.value)
                          WHERE [key] COLLATE Latin1_General_100_BIN2 NOT IN
                            (N'PublicIdCloudinary',N'UrlSegura',N'NombreArchivo',N'Formato',N'TamanoBytes'))
               OR EXISTS (SELECT 1 FROM OPENJSON(f.value)
                          GROUP BY [key] COLLATE Latin1_General_100_BIN2 HAVING COUNT(*) <> 1)
               OR EXISTS (SELECT 1 FROM OPENJSON(f.value)
                          WHERE ([key] COLLATE Latin1_General_100_BIN2 = N'TamanoBytes' AND [type] <> 2)
                             OR ([key] COLLATE Latin1_General_100_BIN2 <> N'TamanoBytes' AND [type] <> 1))
        ) THROW 51608, 'Metadatos de foto incompletos, duplicados o con tipos incorrectos.', 1;

        DECLARE @FotosCrudas TABLE
            (Posicion INT, PublicId NVARCHAR(MAX), Url NVARCHAR(MAX), Nombre NVARCHAR(MAX), Formato NVARCHAR(MAX), BytesTexto NVARCHAR(MAX));
        INSERT @FotosCrudas
        SELECT CONVERT(INT,f.[key])+1, LTRIM(RTRIM(j.PublicId)), LTRIM(RTRIM(j.Url)),
               LTRIM(RTRIM(j.Nombre)), LOWER(LTRIM(RTRIM(j.Formato))), j.BytesTexto
        FROM OPENJSON(@FotosJson) AS f
        CROSS APPLY OPENJSON(f.value) WITH
        (
            PublicId NVARCHAR(MAX) '$.PublicIdCloudinary', Url NVARCHAR(MAX) '$.UrlSegura',
            Nombre NVARCHAR(MAX) '$.NombreArchivo', Formato NVARCHAR(MAX) '$.Formato', BytesTexto NVARCHAR(MAX) '$.TamanoBytes'
        ) AS j;
        IF EXISTS
        (
            SELECT 1 FROM @FotosCrudas
            WHERE NULLIF(PublicId,N'') IS NULL OR DATALENGTH(PublicId) > 1000
               OR Url IS NULL OR Url NOT LIKE N'https://%' OR LEN(Url) <= 8 OR DATALENGTH(Url) > 4096
               OR NULLIF(Nombre,N'') IS NULL OR DATALENGTH(Nombre) > 510
               OR NULLIF(Formato,N'') IS NULL OR DATALENGTH(Formato) > 40
               OR Formato COLLATE Latin1_General_100_BIN2 LIKE N'%[^a-z0-9]%'
               OR TRY_CONVERT(BIGINT,BytesTexto) IS NULL OR TRY_CONVERT(BIGINT,BytesTexto) <= 0
               OR BytesTexto LIKE N'%.%' OR BytesTexto LIKE N'%e%' OR BytesTexto LIKE N'%E%'
        ) THROW 51608, 'Revise identificador, URL HTTPS, nombre, formato y tamano entero positivo de cada foto.', 1;
        DECLARE @Fotos TABLE
            (NumeroFoto TINYINT, PublicIdCloudinary NVARCHAR(500), UrlSegura NVARCHAR(2048), NombreArchivo NVARCHAR(255), Formato VARCHAR(20), TamanoBytes BIGINT);
        INSERT @Fotos SELECT Posicion, PublicId, Url, Nombre, CONVERT(VARCHAR(20),Formato), CONVERT(BIGINT,BytesTexto) FROM @FotosCrudas;

        IF @TranInicial = 0 BEGIN TRANSACTION;
        ELSE
        BEGIN
            SAVE TRANSACTION EnviarDeclaracion;
            SET @SavepointCreado = 1;
        END;
        -- Todas las operaciones del negocio deben mantener este orden: cuenta -> propiedad.
        IF NOT EXISTS
        (
            SELECT 1 FROM dbo.CuentaAcceso AS c WITH (UPDLOCK,HOLDLOCK)
            JOIN dbo.Rol AS r WITH (HOLDLOCK) ON r.Id = c.IdRol
            WHERE c.Id = @IdCuentaDueno AND c.Estado = 'Activa' AND r.Nombre = N'Propietario'
        ) THROW 51609, 'Se requiere una cuenta Activa con rol Propietario.', 1;

        IF @IdPropiedad IS NULL
        BEGIN
            SET @Ahora = SYSUTCDATETIME();
            INSERT dbo.Propiedad (IdCuentaDueno,Estado,FechaRegistro,Nombre)
                VALUES (@IdCuentaDueno,'PendienteEvaluacion',@Ahora,@Nombre);
            SET @IdPropiedadLocal = CONVERT(INT,SCOPE_IDENTITY());
            SET @NumeroEnvio = 1;
        END
        ELSE
        BEGIN
            SELECT @IdPropiedadLocal = Id, @DuenoActual = IdCuentaDueno, @EstadoAnterior = Estado,
                   @Nombre = Nombre,
                   @FechaDesactivacion = FechaDesactivacion
            FROM dbo.Propiedad WITH (UPDLOCK,HOLDLOCK) WHERE Id = @IdPropiedad;
            IF @IdPropiedadLocal IS NULL OR @DuenoActual <> @IdCuentaDueno
                THROW 51610, 'La propiedad no esta disponible para esta cuenta.', 1;
            IF @EstadoAnterior <> 'Rechazada' OR @FechaDesactivacion IS NOT NULL
                THROW 51611, 'Solo puede reenviar una propiedad Rechazada que no este desactivada.', 1;
            IF EXISTS
            (
                SELECT 1 FROM dbo.AsignacionVisita AS a WITH (HOLDLOCK)
                JOIN dbo.DeclaracionDueno AS d WITH (HOLDLOCK) ON d.Id = a.IdDeclaracion
                WHERE d.IdPropiedad = @IdPropiedad AND a.Estado IN ('PendienteAceptacion','Aceptada','EnVisita')
            ) THROW 51612, 'La propiedad conserva una asignacion activa; debe resolverse antes de reenviar.', 1;
            IF EXISTS (SELECT 1 FROM dbo.PlanPago WITH (HOLDLOCK) WHERE IdPropiedad = @IdPropiedad AND Estado = 'Activo')
                THROW 51613, 'La propiedad conserva un plan Activo; no puede reenviarse en ese estado.', 1;
            SELECT @UltimoEnvio = MAX(NumeroEnvio) FROM dbo.DeclaracionDueno WITH (UPDLOCK,HOLDLOCK) WHERE IdPropiedad = @IdPropiedad;
            IF @UltimoEnvio = 2147483647
                THROW 51614, 'Se alcanzo el limite tecnico INT del correlativo; requiere migracion.', 1;
            SET @NumeroEnvio = COALESCE(@UltimoEnvio,0)+1;
            SET @Ahora = SYSUTCDATETIME();
            SELECT @ValorAnterior = (SELECT @IdPropiedad AS IdPropiedad,@EstadoAnterior AS Estado,@UltimoEnvio AS NumeroEnvio FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
            UPDATE dbo.Propiedad SET Estado = 'PendienteEvaluacion' WHERE Id = @IdPropiedad;
        END;

        INSERT dbo.DeclaracionDueno
        (
            IdPropiedad,NumeroEnvio,Hectareas,Latitud,Longitud,Direccion,Provincia,Canton,Distrito,
            PendienteDeclarada,TieneRiosQuebradas,CantidadNacientes,TipoVegetacion,VegetacionOtra,UsoSuelo,ComentarioDueno,FechaEnvio
        )
        VALUES (@IdPropiedadLocal,@NumeroEnvio,@Hectareas,@Latitud,@Longitud,@Direccion,@Provincia,@Canton,@Distrito,
                @PendienteDeclarada,@TieneRiosQuebradas,@CantidadNacientes,@TipoVegetacion,@VegetacionOtra,@UsoSuelo,@ComentarioDueno,@Ahora);
        SET @IdDeclaracionLocal = CONVERT(INT,SCOPE_IDENTITY());
        INSERT dbo.FotoDeclaracion (IdDeclaracion,NumeroFoto,PublicIdCloudinary,UrlSegura,NombreArchivo,Formato,TamanoBytes,FechaCarga)
        SELECT @IdDeclaracionLocal,NumeroFoto,PublicIdCloudinary,UrlSegura,NombreArchivo,Formato,TamanoBytes,@Ahora FROM @Fotos;
        SELECT @ValorNuevo =
        (
            SELECT d.*,JSON_QUERY((SELECT NumeroFoto,PublicIdCloudinary,UrlSegura,NombreArchivo,Formato,TamanoBytes
                                   FROM dbo.FotoDeclaracion WHERE IdDeclaracion = d.Id ORDER BY NumeroFoto FOR JSON PATH)) AS Fotos
            FROM dbo.DeclaracionDueno AS d WHERE d.Id = @IdDeclaracionLocal FOR JSON PATH,WITHOUT_ARRAY_WRAPPER
        );
        INSERT dbo.RegistroAuditoria (IdCuentaAcceso,Accion,TipoEntidadAfectada,IdentificadorAfectado,ValorAnterior,ValorNuevo,FechaHora)
        VALUES (@IdCuentaDueno,CASE WHEN @IdPropiedad IS NULL THEN N'RegistrarPropiedad' ELSE N'ReenviarDeclaracion' END,
                N'DeclaracionDueno',@IdDeclaracionLocal,@ValorAnterior,@ValorNuevo,@Ahora);
        IF @TranInicial = 0 COMMIT TRANSACTION;
        SELECT @IdPropiedadResultado = @IdPropiedadLocal, @IdDeclaracionResultado = @IdDeclaracionLocal, @NumeroEnvioResultado = @NumeroEnvio;
        IF @MostrarResultado = 1
            SELECT @IdPropiedadLocal AS IdPropiedad,@IdDeclaracionLocal AS IdDeclaracion,@NumeroEnvio AS NumeroEnvio,
                   @Nombre AS Nombre,
                   'PendienteEvaluacion' AS Estado,(SELECT COUNT(*) FROM @Fotos) AS FotosRegistradas;
    END TRY
    BEGIN CATCH
        IF @TranInicial = 0 AND XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        ELSE IF @SavepointCreado = 1 AND XACT_STATE() = 1 ROLLBACK TRANSACTION EnviarDeclaracion;
        SELECT @IdPropiedadResultado = NULL, @IdDeclaracionResultado = NULL, @NumeroEnvioResultado = NULL;
        THROW;
    END CATCH;
END;
GO
