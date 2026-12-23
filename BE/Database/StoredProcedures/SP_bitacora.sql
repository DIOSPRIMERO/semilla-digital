/* =====================================================================
   Consulta de la bitacora (PBI 46)

     Obtener bitacora -> registros de RegistroAuditoria con filtros de
                         fecha, usuario y accion (CA1), con la fecha y la hora,
                         el usuario, el rol, la accion y la finca o el dato
                         afectado (CA2)
     Obtener filtros  -> usuarios y acciones que aparecen en la bitacora

   Solo lectura. El rol del que consulta (administrador, CA3) lo valida el API.
   Requiere SP_auditoria.sql (columna IdRol).
   Las fechas se guardan en UTC; el API convierte las fechas de Costa Rica.
   ===================================================================== */

CREATE OR ALTER PROCEDURE dbo.SP_OBTENER_BITACORA
    @DesdeUtc DATETIME2(3) = NULL,      -- incluido
    @HastaUtc DATETIME2(3) = NULL,      -- excluido
    @IdCuentaAcceso INT = NULL,
    @Accion NVARCHAR(200) = NULL,
    @Maximo INT = 500
AS
BEGIN
    SET NOCOUNT ON;
    SET @Accion = NULLIF(LTRIM(RTRIM(@Accion)), N'');
    IF @Maximo IS NULL OR @Maximo <= 0 OR @Maximo > 2000 SET @Maximo = 500;

    SELECT TOP (@Maximo)
           r.Id,
           r.FechaHora,
           r.IdCuentaAcceso,
           c.Nombre AS NombreUsuario,
           -- el rol que tenia la cuenta en ese momento; los registros sin rol usan el actual
           COALESCE(r.IdRol, c.IdRol) AS IdRol,
           rol.Nombre AS NombreRol,
           r.Accion,
           r.TipoEntidadAfectada,
           r.IdentificadorAfectado,
           finca.IdPropiedad,
           afectada.Nombre AS NombreCuentaAfectada,
           r.ValorAnterior,
           r.ValorNuevo
    FROM dbo.RegistroAuditoria AS r
    JOIN dbo.CuentaAcceso AS c ON c.Id = r.IdCuentaAcceso
    JOIN dbo.Rol AS rol ON rol.Id = COALESCE(r.IdRol, c.IdRol)
    -- finca afectada, segun el tipo de entidad
    OUTER APPLY
    (
        SELECT TOP (1) x.IdPropiedad
        FROM
        (
            SELECT r.IdentificadorAfectado AS IdPropiedad
            WHERE r.TipoEntidadAfectada = N'Propiedad'
            UNION ALL
            SELECT d.IdPropiedad FROM dbo.DeclaracionDueno AS d
            WHERE r.TipoEntidadAfectada = N'DeclaracionDueno' AND d.Id = r.IdentificadorAfectado
            UNION ALL
            SELECT d.IdPropiedad FROM dbo.AsignacionVisita AS a JOIN dbo.DeclaracionDueno AS d ON d.Id = a.IdDeclaracion
            WHERE r.TipoEntidadAfectada = N'AsignacionVisita' AND a.Id = r.IdentificadorAfectado
            UNION ALL
            SELECT d.IdPropiedad FROM dbo.VersionTecnica AS v
            JOIN dbo.AsignacionVisita AS a ON a.Id = v.IdAsignacion
            JOIN dbo.DeclaracionDueno AS d ON d.Id = a.IdDeclaracion
            WHERE r.TipoEntidadAfectada IN (N'VersionTecnica', N'CalculoAprobacion') AND v.Id = r.IdentificadorAfectado
        ) AS x
    ) AS finca
    -- cuenta afectada (crear cuentas, cambios de rol o de estado)
    LEFT JOIN dbo.CuentaAcceso AS afectada
        ON r.TipoEntidadAfectada = N'CuentaAcceso' AND afectada.Id = r.IdentificadorAfectado
    WHERE (@DesdeUtc IS NULL OR r.FechaHora >= @DesdeUtc)
      AND (@HastaUtc IS NULL OR r.FechaHora < @HastaUtc)
      AND (@IdCuentaAcceso IS NULL OR r.IdCuentaAcceso = @IdCuentaAcceso)
      AND (@Accion IS NULL OR r.Accion = @Accion)
    ORDER BY r.FechaHora DESC, r.Id DESC;
END;
GO

CREATE OR ALTER PROCEDURE dbo.SP_OBTENER_FILTROS_BITACORA
AS
BEGIN
    SET NOCOUNT ON;

    -- una sola tabla para las dos listas: Tipo = Usuario o Accion
    SELECT N'Usuario' AS Tipo, CONVERT(NVARCHAR(200), c.Id) AS Valor, c.Nombre AS Texto
    FROM dbo.CuentaAcceso AS c
    WHERE EXISTS (SELECT 1 FROM dbo.RegistroAuditoria AS r WHERE r.IdCuentaAcceso = c.Id)
    UNION ALL
    SELECT DISTINCT N'Accion', r.Accion, r.Accion
    FROM dbo.RegistroAuditoria AS r
    ORDER BY Tipo, Texto;
END;
GO
