/* =====================================================================
   Planes de pago para la pantalla Pagos del administrador. Solo lectura.
   Incluye las fincas aprobadas que todavía no tienen el plan activado
   (EstadoPlan = Pendiente).
   Requiere SP_plan_aprobado.sql y SP_resolucion_evaluacion.sql.
   ===================================================================== */
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE dbo.SP_LISTAR_PLANES_PAGO
    @IdCuentaAcceso INT
AS
BEGIN
    SET NOCOUNT ON;
    EXEC dbo.SP_VERIFICAR_CUENTA_ROL @IdCuentaAcceso, N'Administrador';

    DECLARE @Hoy DATE = CONVERT(DATE, DATEADD(HOUR, -6, SYSUTCDATETIME()));
    DECLARE @Periodo DATE = DATEFROMPARTS(YEAR(@Hoy), MONTH(@Hoy), 1);

    SELECT p.Id AS IdPropiedad, p.Nombre, c.Nombre AS Propietario, aprobada.IdVersionTecnica,
           TRY_CONVERT(DECIMAL(19,2), JSON_VALUE(calculo.ResultadoJson, '$.Deducciones.MontoNeto')) AS PagoMensual,
           pl.Id AS IdPlan,
           COALESCE(pl.Estado, 'Pendiente') AS EstadoPlan,
           COALESCE(DATEADD(MONTH, 1, ultimo.Periodo), pl.PrimerPeriodo) AS ProximoPago,
           ultimo.Periodo AS UltimoPago,
           -- le toca pago este mes y todavía no se ha generado
           CONVERT(BIT, CASE WHEN pl.Estado = 'Activo' AND pl.PrimerPeriodo <= @Periodo
               AND (ultimo.Periodo IS NULL OR ultimo.Periodo < @Periodo) THEN 1 ELSE 0 END) AS PagoPendienteMes
    FROM dbo.Propiedad AS p
    JOIN dbo.CuentaAcceso AS c ON c.Id = p.IdCuentaDueno
    CROSS APPLY (
        SELECT TOP (1) v.Id AS IdVersionTecnica, v.Resultado
        FROM dbo.VersionTecnica AS v
        JOIN dbo.AsignacionVisita AS a ON a.Id = v.IdAsignacion
        JOIN dbo.DeclaracionDueno AS d ON d.Id = a.IdDeclaracion
        WHERE d.IdPropiedad = p.Id AND v.Resultado IS NOT NULL
        ORDER BY v.FechaEvaluacion DESC, v.Id DESC
    ) AS aprobada
    JOIN dbo.CalculoAprobacion AS calculo ON calculo.IdVersionTecnica = aprobada.IdVersionTecnica
    LEFT JOIN dbo.PlanPago AS pl ON pl.IdVersionTecnicaOrigen = aprobada.IdVersionTecnica
    OUTER APPLY (SELECT MAX(pago.Periodo) AS Periodo FROM dbo.PagoSimulado AS pago WHERE pago.IdPlan = pl.Id) AS ultimo
    WHERE aprobada.Resultado = 'Aprobada'
    ORDER BY CASE WHEN pl.Id IS NULL THEN 0 ELSE 1 END, p.Nombre, p.Id;
END;
GO
