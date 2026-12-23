SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO
CREATE OR ALTER PROCEDURE dbo.SP_OBTENER_DECLARACIONES_PROPIEDAD
    @IdCuentaDueno INT,
    @IdPropiedad INT
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (
        SELECT 1 FROM dbo.CuentaAcceso c JOIN dbo.Rol r ON r.Id = c.IdRol
        WHERE c.Id = @IdCuentaDueno AND c.Estado = 'Activa' AND r.Nombre = N'Propietario'
    )
        THROW 51609, 'Se requiere una cuenta Activa con rol Propietario.', 1;

    IF NOT EXISTS (SELECT 1 FROM dbo.Propiedad WHERE Id = @IdPropiedad AND IdCuentaDueno = @IdCuentaDueno)
        THROW 51610, 'La propiedad no esta disponible para esta cuenta.', 1;

    SELECT d.Id, d.IdPropiedad, p.Nombre, d.NumeroEnvio, d.Hectareas, d.Latitud, d.Longitud,
           d.Direccion, d.Provincia, d.Canton, d.Distrito, d.PendienteDeclarada,
           d.TieneRiosQuebradas, d.CantidadNacientes, d.TipoVegetacion, d.VegetacionOtra,
           d.UsoSuelo, d.ComentarioDueno, d.FechaEnvio,
           (SELECT f.PublicIdCloudinary, f.UrlSegura, f.NombreArchivo, f.Formato, f.TamanoBytes
            FROM dbo.FotoDeclaracion f
            WHERE f.IdDeclaracion = d.Id ORDER BY f.NumeroFoto FOR JSON PATH) AS FotosJson
    FROM dbo.DeclaracionDueno d
    JOIN dbo.Propiedad p ON p.Id = d.IdPropiedad
    WHERE d.IdPropiedad = @IdPropiedad AND p.IdCuentaDueno = @IdCuentaDueno
    ORDER BY d.NumeroEnvio DESC, d.Id DESC;
END;
GO
