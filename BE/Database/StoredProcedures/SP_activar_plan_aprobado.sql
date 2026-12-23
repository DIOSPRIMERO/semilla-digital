SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE dbo.SP_ACTIVAR_PLAN_APROBADO
    @IdCuentaAdministrador INT,
    @IdPropiedad INT,
    @IdVersionTecnica INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @Inicial INT = @@TRANCOUNT, @IdPlan INT, @Creado BIT, @AhoraUtc DATETIME2(3),
            @Estado VARCHAR(30), @Despues NVARCHAR(MAX);
    BEGIN TRY
        IF @Inicial = 0 BEGIN TRANSACTION;
        ELSE SAVE TRANSACTION ActivarPlan108;

        IF NOT EXISTS (SELECT 1 FROM dbo.CuentaAcceso c JOIN dbo.Rol r ON r.Id = c.IdRol
            WHERE c.Id = @IdCuentaAdministrador AND c.Estado = 'Activa' AND r.Nombre = N'Administrador')
            THROW 53806, 'Se requiere una cuenta administradora activa.', 1;

        SELECT @Estado = Estado FROM dbo.Propiedad WITH (UPDLOCK,HOLDLOCK) WHERE Id = @IdPropiedad;
        SET @AhoraUtc = SYSUTCDATETIME();
        EXEC dbo.SP_PREPARAR_PLAN_APROBADO @IdPropiedad, @IdVersionTecnica, @AhoraUtc, @IdPlan OUTPUT, @Creado OUTPUT;

        IF @Creado = 1
        BEGIN
            UPDATE dbo.Propiedad SET Estado = 'Activa' WHERE Id = @IdPropiedad AND Estado = 'Aprobada';
            IF @@ROWCOUNT <> 1
                THROW 53801, 'La finca ya no permite activacion.', 1;

            SET @Despues = (SELECT 'Activa' AS Estado, p.Id AS IdPlan, p.IdVersionTecnicaOrigen AS IdVersionTecnica,
                c.IdConfiguracionPago, p.FechaActivacion, p.PrimerPeriodo
                FROM dbo.PlanPago p JOIN dbo.CalculoAprobacion c ON c.IdVersionTecnica = p.IdVersionTecnicaOrigen
                WHERE p.Id = @IdPlan FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
            INSERT dbo.RegistroAuditoria (IdCuentaAcceso, Accion, TipoEntidadAfectada,
                IdentificadorAfectado, ValorAnterior, ValorNuevo, FechaHora)
            VALUES (@IdCuentaAdministrador, N'ActivarPlanPago', N'Propiedad', @IdPropiedad,
                N'{"Estado":"Aprobada"}', @Despues, @AhoraUtc);
        END;

        IF @Inicial = 0 COMMIT TRANSACTION;
        SELECT p.Id AS IdPlan, p.IdPropiedad, d.Id AS IdDeclaracion, c.IdVersionTecnica,
               c.IdConfiguracionPago AS IdConfiguracion, p.FechaActivacion, p.PrimerPeriodo,
               'Activa' AS EstadoPropiedad, c.ResultadoJson AS CalculoJson
        FROM dbo.PlanPago p JOIN dbo.CalculoAprobacion c ON c.IdVersionTecnica = p.IdVersionTecnicaOrigen
        JOIN dbo.VersionTecnica v ON v.Id = c.IdVersionTecnica
        JOIN dbo.AsignacionVisita a ON a.Id = v.IdAsignacion
        JOIN dbo.DeclaracionDueno d ON d.Id = a.IdDeclaracion
        WHERE p.Id = @IdPlan;
    END TRY
    BEGIN CATCH
        IF @Inicial = 0 AND XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        ELSE IF @Inicial > 0 AND XACT_STATE() = 1 ROLLBACK TRANSACTION ActivarPlan108;
        THROW;
    END CATCH;
END;
GO
