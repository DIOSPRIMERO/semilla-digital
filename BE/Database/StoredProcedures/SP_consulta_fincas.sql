/* =====================================================================
   Consulta de fincas para el administrador y el ingeniero. Solo lectura.

     Listar  -> todas las fincas con su propietario y ubicación (administrador)
     Detalle -> declaración vigente, visita, decisión y plan de una finca

   El ingeniero solo ve el detalle de una finca que está en la cola
   o que tiene asignada.
   Requiere SP_plan_aprobado.sql y SP_resolucion_evaluacion.sql.
   Errores: 52501 cuenta sin permiso, 52511 la finca no existe,
            52512 la finca no está disponible para el ingeniero.
   ===================================================================== */
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE dbo.SP_LISTAR_PROPIEDADES
    @IdCuentaAcceso INT
AS
BEGIN
    SET NOCOUNT ON;
    EXEC dbo.SP_VERIFICAR_CUENTA_ROL @IdCuentaAcceso, N'Administrador';

    SELECT p.Id AS IdPropiedad, p.Nombre, p.Estado, p.FechaRegistro, c.Nombre AS Propietario,
           d.Provincia, d.Canton, d.Distrito, d.Hectareas
    FROM dbo.Propiedad AS p
    JOIN dbo.CuentaAcceso AS c ON c.Id = p.IdCuentaDueno
    CROSS APPLY (
        SELECT TOP (1) x.Provincia, x.Canton, x.Distrito, x.Hectareas
        FROM dbo.DeclaracionDueno AS x
        WHERE x.IdPropiedad = p.Id
        ORDER BY x.NumeroEnvio DESC
    ) AS d
    ORDER BY p.FechaRegistro DESC, p.Id DESC;
END;
GO

CREATE OR ALTER PROCEDURE dbo.SP_OBTENER_DETALLE_PROPIEDAD
    @IdCuentaAcceso INT,
    @IdPropiedad INT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Rol NVARCHAR(50), @Estado VARCHAR(30);
    SELECT @Rol = r.Nombre
    FROM dbo.CuentaAcceso AS c JOIN dbo.Rol AS r ON r.Id = c.IdRol
    WHERE c.Id = @IdCuentaAcceso AND c.Estado = 'Activa';
    IF @Rol IS NULL OR @Rol NOT IN (N'Administrador', N'IngenieroForestal')
        THROW 52501, 'La cuenta no esta activa o no tiene permiso para esta consulta.', 1;

    SELECT @Estado = Estado FROM dbo.Propiedad WHERE Id = @IdPropiedad;
    IF @Estado IS NULL
        THROW 52511, 'La finca no existe.', 1;

    IF @Rol = N'IngenieroForestal' AND @Estado <> 'PendienteEvaluacion' AND NOT EXISTS (
        SELECT 1 FROM dbo.AsignacionVisita AS a
        JOIN dbo.DeclaracionDueno AS d ON d.Id = a.IdDeclaracion
        WHERE d.IdPropiedad = @IdPropiedad AND a.IdCuentaIngeniero = @IdCuentaAcceso
          AND a.Estado IN ('PendienteAceptacion','Aceptada','EnVisita','Completada')
    )
        THROW 52512, 'La finca no esta disponible para esta cuenta.', 1;

    SELECT p.Id AS IdPropiedad, p.Nombre, p.Estado, p.FechaRegistro, c.Nombre AS Propietario,
           d.NumeroEnvio, d.FechaEnvio, d.Hectareas, d.Latitud, d.Longitud, d.Direccion,
           d.Provincia, d.Canton, d.Distrito, d.PendienteDeclarada, d.TieneRiosQuebradas,
           d.CantidadNacientes, d.TipoVegetacion, d.VegetacionOtra, d.UsoSuelo, d.ComentarioDueno,
           (SELECT f.NumeroFoto, f.UrlSegura, f.NombreArchivo
            FROM dbo.FotoDeclaracion AS f WHERE f.IdDeclaracion = d.Id
            ORDER BY f.NumeroFoto FOR JSON PATH) AS FotosJson,
           visita.EstadoVisita, visita.Ingeniero,
           v.Id AS IdVersionTecnica, v.Resultado, v.MotivoRechazo, v.Observaciones, v.FechaEvaluacion,
           v.TieneDiscrepancias, v.HectareasValidadas, v.PendienteValidada, v.TieneRiosQuebradasValidado,
           v.CantidadNacientesValidada, v.TipoVegetacionValidada, v.VegetacionOtraValidada, v.UsoSueloValidado,
           (SELECT e.UrlSegura, e.NombreArchivo, e.Observacion
            FROM dbo.Evidencia AS e WHERE e.IdVersionTecnica = v.Id
            ORDER BY e.Id FOR JSON PATH) AS EvidenciasJson,
           TRY_CONVERT(DECIMAL(19,2), JSON_VALUE(calculo.ResultadoJson, '$.Deducciones.MontoNeto')) AS PagoMensual,
           pl.Id AS IdPlan, pl.Estado AS EstadoPlan, pl.FechaActivacion,
           COALESCE(DATEADD(MONTH, 1, ultimo.Periodo), pl.PrimerPeriodo) AS ProximoPago
    FROM dbo.Propiedad AS p
    JOIN dbo.CuentaAcceso AS c ON c.Id = p.IdCuentaDueno
    CROSS APPLY (
        SELECT TOP (1) x.* FROM dbo.DeclaracionDueno AS x
        WHERE x.IdPropiedad = p.Id ORDER BY x.NumeroEnvio DESC
    ) AS d
    -- última visita de la declaración vigente que sigue activa o ya terminó
    OUTER APPLY (
        SELECT TOP (1) a.Id, a.Estado AS EstadoVisita, ci.Nombre AS Ingeniero
        FROM dbo.AsignacionVisita AS a JOIN dbo.CuentaAcceso AS ci ON ci.Id = a.IdCuentaIngeniero
        WHERE a.IdDeclaracion = d.Id AND a.Estado NOT IN ('Declinada','Cancelada')
        ORDER BY a.FechaAsignacion DESC, a.Id DESC
    ) AS visita
    LEFT JOIN dbo.VersionTecnica AS v ON v.IdAsignacion = visita.Id AND v.Resultado IS NOT NULL
    LEFT JOIN dbo.CalculoAprobacion AS calculo ON calculo.IdVersionTecnica = v.Id
    LEFT JOIN dbo.PlanPago AS pl ON pl.IdVersionTecnicaOrigen = v.Id
    OUTER APPLY (SELECT MAX(pago.Periodo) AS Periodo FROM dbo.PagoSimulado AS pago WHERE pago.IdPlan = pl.Id) AS ultimo
    WHERE p.Id = @IdPropiedad;
END;
GO
