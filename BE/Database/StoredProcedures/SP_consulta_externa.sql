-- tasks 79 a 81: coordenadas de la finca para consultar el clima y la elevación
-- usa DeclaracionDueno, no cambia tablas; error propio 52301

-- devuelve las coordenadas de la última declaración de la finca
CREATE OR ALTER PROCEDURE dbo.SP_OBTENER_COORDENADAS_PROPIEDAD
    @IdPropiedad INT
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.DeclaracionDueno WHERE IdPropiedad = @IdPropiedad)
        THROW 52301, 'La finca no existe o no tiene coordenadas registradas.', 1;

    SELECT TOP (1) d.IdPropiedad, d.Latitud, d.Longitud
    FROM dbo.DeclaracionDueno d
    WHERE d.IdPropiedad = @IdPropiedad
    ORDER BY d.NumeroEnvio DESC;
END
GO
