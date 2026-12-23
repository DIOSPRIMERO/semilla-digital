/* =====================================================================
   Consultas sobre la configuración de pago. Solo lectura.

     Historial -> todas las versiones con quien las guardó (administrador)
     Simulador -> versión vigente para el simulador del propietario;
                  son valores públicos del programa, no llevan auditoría
   Requiere SP_configuracion_pago.sql.
   ===================================================================== */
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE dbo.SP_OBTENER_HISTORIAL_CONFIGURACION
    @IdCuentaAcceso INT
AS
BEGIN
    SET NOCOUNT ON;
    EXEC dbo.SP_VERIFICAR_CUENTA_ROL @IdCuentaAcceso, N'Administrador';

    SELECT cp.Id, cp.IdCuentaAdministrador, cp.TarifaPorHectarea, cp.BonificacionBosquePrimarioPct,
           cp.BonificacionBosqueSecundarioPct, cp.BonificacionPlantacionPct, cp.BonificacionRiosQuebradasPct,
           cp.BonificacionPorNacientePct, cp.BonificacionPendienteInclinadaPct, cp.BonificacionPendienteMuyInclinadaPct,
           cp.TopeBonificacionPct, cp.DeduccionPlataformaPct, cp.DeduccionIngenieroPct,
           cp.VigenciaDesde, cp.VigenciaHasta, cp.FechaCreacion, c.Nombre AS NombreAdministrador
    FROM dbo.ConfiguracionPago AS cp
    JOIN dbo.CuentaAcceso AS c ON c.Id = cp.IdCuentaAdministrador
    ORDER BY cp.VigenciaDesde, cp.Id;
END;
GO

CREATE OR ALTER PROCEDURE dbo.SP_OBTENER_CONFIGURACION_SIMULADOR
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Ahora DATETIME2(3) = SYSUTCDATETIME(), @Id INT;
    SELECT @Id = Id FROM dbo.ConfiguracionPago
    WHERE VigenciaDesde <= @Ahora AND (VigenciaHasta IS NULL OR @Ahora < VigenciaHasta);
    IF @@ROWCOUNT <> 1
        THROW 53000, 'Debe existir exactamente una configuracion vigente.', 1;

    SELECT Id, IdCuentaAdministrador, TarifaPorHectarea, BonificacionBosquePrimarioPct, BonificacionBosqueSecundarioPct,
           BonificacionPlantacionPct, BonificacionRiosQuebradasPct, BonificacionPorNacientePct,
           BonificacionPendienteInclinadaPct, BonificacionPendienteMuyInclinadaPct, TopeBonificacionPct,
           DeduccionPlataformaPct, DeduccionIngenieroPct, VigenciaDesde, VigenciaHasta, FechaCreacion
    FROM dbo.ConfiguracionPago WHERE Id = @Id;
END;
GO
