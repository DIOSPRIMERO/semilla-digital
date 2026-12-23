/* =====================================================================
   Matriz de permisos por rol (pantalla Roles y permisos). Solo lectura:
   los roles y sus permisos son fijos y el API los valida en cada endpoint.
   ===================================================================== */
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE dbo.SP_OBTENER_MATRIZ_PERMISOS
AS
BEGIN
    SET NOCOUNT ON;
    SELECT p.Id, p.Nombre, p.Descripcion,
           CONVERT(BIT, MAX(CASE WHEN rp.IdRol = 1 THEN 1 ELSE 0 END)) AS Propietario,
           CONVERT(BIT, MAX(CASE WHEN rp.IdRol = 2 THEN 1 ELSE 0 END)) AS IngenieroForestal,
           CONVERT(BIT, MAX(CASE WHEN rp.IdRol = 3 THEN 1 ELSE 0 END)) AS Administrador
    FROM dbo.Permiso AS p
    LEFT JOIN dbo.RolPermiso AS rp ON rp.IdPermiso = p.Id
    GROUP BY p.Id, p.Nombre, p.Descripcion
    ORDER BY p.Id;
END;
GO
