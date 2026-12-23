-- Ejecutar después de SP_plan_aprobado.sql y SP_activar_plan_aprobado.sql.
-- Copia el cálculo confirmado; no consulta la configuración vigente ni recalcula fórmulas.
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- El esquema vigente ya incluye UQ_PagoSimulado_Plan_Periodo. No duplicar el índice.
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes i
    WHERE i.object_id=OBJECT_ID('dbo.PagoSimulado') AND i.is_unique=1 AND i.is_disabled=0 AND i.has_filter=0
      AND (SELECT COUNT(*) FROM sys.index_columns k WHERE k.object_id=i.object_id AND k.index_id=i.index_id AND k.key_ordinal>0)=2
      AND EXISTS(SELECT 1 FROM sys.index_columns k JOIN sys.columns c ON c.object_id=k.object_id AND c.column_id=k.column_id
                 WHERE k.object_id=i.object_id AND k.index_id=i.index_id AND k.key_ordinal>0 AND c.name='IdPlan')
      AND EXISTS(SELECT 1 FROM sys.index_columns k JOIN sys.columns c ON c.object_id=k.object_id AND c.column_id=k.column_id
                 WHERE k.object_id=i.object_id AND k.index_id=i.index_id AND k.key_ordinal>0 AND c.name='Periodo')
)
    CREATE UNIQUE INDEX UX_PagoSimulado_Plan_Periodo ON dbo.PagoSimulado(IdPlan,Periodo);
GO

CREATE OR ALTER PROCEDURE dbo.SP_OBTENER_PLANES_MENSUALIDAD
    @IdCuentaAdministrador INT,
    @Periodo DATE
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS(SELECT 1 FROM dbo.CuentaAcceso c JOIN dbo.Rol r ON r.Id=c.IdRol
        WHERE c.Id=@IdCuentaAdministrador AND c.Estado='Activa' AND r.Nombre=N'Administrador')
        THROW 53806,'Se requiere una cuenta administradora activa.',1;
    DECLARE @Hoy DATE=CONVERT(DATE,DATEADD(HOUR,-6,SYSUTCDATETIME()));
    IF @Periodo IS NULL OR @Periodo<>DATEFROMPARTS(YEAR(@Hoy),MONTH(@Hoy),1)
        THROW 53810,'Solo se permite la mensualidad del mes actual de Costa Rica.',1;

    SELECT p.Id AS IdPlan FROM dbo.PlanPago p JOIN dbo.Propiedad f ON f.Id=p.IdPropiedad
    WHERE p.Estado='Activo' AND p.FechaDesactivacion IS NULL AND p.PrimerPeriodo<=@Periodo
      AND f.Estado='Activa' AND f.FechaDesactivacion IS NULL
    ORDER BY p.Id;
END;
GO

CREATE OR ALTER PROCEDURE dbo.SP_GENERAR_PAGO_MENSUAL
    @IdCuentaAdministrador INT,
    @IdPlan INT,
    @Periodo DATE
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @Inicial INT=@@TRANCOUNT, @Propiedad INT, @Version INT, @Configuracion INT,
        @IdPago INT, @Json NVARCHAR(MAX), @EstadoFinca VARCHAR(30), @BajaFinca DATETIME2(3),
        @EstadoPlan VARCHAR(15), @BajaPlan DATETIME2(3), @PrimerPeriodo DATE, @Ahora DATETIME2(3)=SYSUTCDATETIME();
    BEGIN TRY
        IF @Inicial=0 BEGIN TRANSACTION;
        ELSE SAVE TRANSACTION MensualidadPlan;
        IF NOT EXISTS(SELECT 1 FROM dbo.CuentaAcceso c JOIN dbo.Rol r ON r.Id=c.IdRol
            WHERE c.Id=@IdCuentaAdministrador AND c.Estado='Activa' AND r.Nombre=N'Administrador')
            THROW 53806,'Se requiere una cuenta administradora activa.',1;
        DECLARE @Hoy DATE=CONVERT(DATE,DATEADD(HOUR,-6,@Ahora));
        IF @Periodo IS NULL OR @Periodo<>DATEFROMPARTS(YEAR(@Hoy),MONTH(@Hoy),1)
            THROW 53810,'Solo se permite la mensualidad del mes actual de Costa Rica.',1;

        -- Mismo orden de bloqueo que la activación: finca y luego plan.
        SELECT @Propiedad=IdPropiedad FROM dbo.PlanPago WHERE Id=@IdPlan;
        SELECT @EstadoFinca=Estado,@BajaFinca=FechaDesactivacion
        FROM dbo.Propiedad WITH(UPDLOCK,HOLDLOCK) WHERE Id=@Propiedad;
        SELECT @Version=IdVersionTecnicaOrigen,@EstadoPlan=Estado,@BajaPlan=FechaDesactivacion,@PrimerPeriodo=PrimerPeriodo
        FROM dbo.PlanPago WITH(UPDLOCK,HOLDLOCK) WHERE Id=@IdPlan AND IdPropiedad=@Propiedad;

        SELECT @IdPago=Id FROM dbo.PagoSimulado WITH(UPDLOCK,HOLDLOCK) WHERE IdPlan=@IdPlan AND Periodo=@Periodo;
        IF @IdPago IS NOT NULL
        BEGIN
            IF @Inicial=0 COMMIT TRANSACTION;
            SELECT @IdPlan AS IdPlan,@IdPago AS IdPago,@Periodo AS Periodo,CONVERT(BIT,0) AS Creado;
            RETURN;
        END;
        IF @EstadoPlan IS NULL OR @EstadoPlan<>'Activo' OR @BajaPlan IS NOT NULL OR @PrimerPeriodo>@Periodo
          OR @EstadoFinca<>'Activa' OR @EstadoFinca IS NULL OR @BajaFinca IS NOT NULL
            THROW 53811,'El plan o la finca no son elegibles para esta mensualidad.',1;

        SELECT @Json=c.ResultadoJson,@Configuracion=c.IdConfiguracionPago
        FROM dbo.CalculoAprobacion c WITH(HOLDLOCK)
        JOIN dbo.VersionTecnica v WITH(HOLDLOCK) ON v.Id=c.IdVersionTecnica
        JOIN dbo.AsignacionVisita a ON a.Id=v.IdAsignacion
        JOIN dbo.DeclaracionDueno d ON d.Id=a.IdDeclaracion
        WHERE c.IdVersionTecnica=@Version AND d.IdPropiedad=@Propiedad
          AND v.Resultado='Aprobada' AND a.Estado='Completada';
        IF @Json IS NULL OR ISJSON(@Json)<>1
            THROW 53812,'El plan no tiene un calculo aprobado completo.',1;

        DECLARE @Datos TABLE (
            Configuracion INT, Area DECIMAL(12,4), Tarifa DECIMAL(19,4), Base DECIMAL(19,2),
            Porcentaje DECIMAL(18,4), Tope DECIMAL(7,4), Reconocido DECIMAL(7,4),
            SinTope DECIMAL(19,2), Redondeo DECIMAL(19,2), Reduccion DECIMAL(19,2), Bonos DECIMAL(19,2),
            Bruto DECIMAL(19,2), PlataformaPct DECIMAL(7,4), IngenieroPct DECIMAL(7,4),
            Plataforma DECIMAL(19,2), Ingeniero DECIMAL(19,2), AjusteIngeniero DECIMAL(19,2),
            Total DECIMAL(19,2), Neto DECIMAL(19,2));
        INSERT @Datos SELECT * FROM OPENJSON(@Json) WITH (
            Configuracion INT '$.IdConfiguracionPago', Area DECIMAL(12,4) '$.HectareasAplicadas',
            Tarifa DECIMAL(19,4) '$.TarifaAplicada', Base DECIMAL(19,2) '$.PagoBase',
            Porcentaje DECIMAL(18,4) '$.Bonificaciones.PorcentajeCalculado', Tope DECIMAL(7,4) '$.Bonificaciones.TopePct',
            Reconocido DECIMAL(7,4) '$.Bonificaciones.PorcentajeReconocido', SinTope DECIMAL(19,2) '$.Bonificaciones.MontoSinTope',
            Redondeo DECIMAL(19,2) '$.Bonificaciones.AjusteRedondeo', Reduccion DECIMAL(19,2) '$.Bonificaciones.MontoReduccionPorTope',
            Bonos DECIMAL(19,2) '$.Bonificaciones.MontoReconocido', Bruto DECIMAL(19,2) '$.Deducciones.MontoBruto',
            PlataformaPct DECIMAL(7,4) '$.Deducciones.PlataformaPct', IngenieroPct DECIMAL(7,4) '$.Deducciones.IngenieroPct',
            Plataforma DECIMAL(19,2) '$.Deducciones.MontoPlataforma', Ingeniero DECIMAL(19,2) '$.Deducciones.MontoIngeniero',
            AjusteIngeniero DECIMAL(19,2) '$.Deducciones.AjusteRedondeoIngeniero',
            Total DECIMAL(19,2) '$.Deducciones.MontoTotalDeducciones', Neto DECIMAL(19,2) '$.Deducciones.MontoNeto');

        DECLARE @Lineas TABLE(Criterio VARCHAR(30),Valor NVARCHAR(100),Cantidad INT,Unitario DECIMAL(7,4),
            Porcentaje DECIMAL(18,4),Monto DECIMAL(19,2));
        INSERT @Lineas
        SELECT l.Criterio,l.Valor,b.Cantidad,b.Unitario,b.Porcentaje,b.Monto
        FROM dbo.VersionTecnica v CROSS APPLY (VALUES
            ('Vegetacion',CONVERT(NVARCHAR(100),v.TipoVegetacionValidada),'$.Bonificaciones.Vegetacion'),
            ('RiosQuebradas',CONVERT(NVARCHAR(100),CASE WHEN v.TieneRiosQuebradasValidado=1 THEN 'Si' ELSE 'No' END),'$.Bonificaciones.RiosQuebradas'),
            ('Nacientes',CONVERT(NVARCHAR(100),v.CantidadNacientesValidada),'$.Bonificaciones.Nacientes'),
            ('Pendiente',CONVERT(NVARCHAR(100),v.PendienteValidada),'$.Bonificaciones.Pendiente')) l(Criterio,Valor,Ruta)
        CROSS APPLY OPENJSON(JSON_QUERY(@Json,l.Ruta)) WITH (
            Cantidad INT '$.Cantidad',Unitario DECIMAL(7,4) '$.PorcentajeUnitario',
            Porcentaje DECIMAL(18,4) '$.Porcentaje',Monto DECIMAL(19,2) '$.Monto') b
        WHERE v.Id=@Version;

        IF (SELECT COUNT(*) FROM @Datos)<>1 OR (SELECT COUNT(*) FROM @Lineas)<>4
          OR EXISTS(SELECT 1 FROM @Lineas WHERE Cantidad IS NULL OR Unitario IS NULL OR Porcentaje IS NULL OR Monto IS NULL)
          OR NOT EXISTS(SELECT 1 FROM @Datos x
            WHERE Configuracion=@Configuracion AND Area>0 AND Tarifa>0 AND Base>=0
              AND Redondeo IS NOT NULL AND AjusteIngeniero IS NOT NULL
              AND SinTope-Reduccion=Bonos AND SinTope=(SELECT SUM(Monto) FROM @Lineas)+Redondeo
              AND Base+Bonos=Bruto AND Plataforma+Ingeniero=Total AND Bruto-Total=Neto
              AND EXISTS(SELECT 1 FROM dbo.CalculoAprobacion c WHERE c.IdVersionTecnica=@Version AND c.HectareasAplicadas=x.Area))
            THROW 53812,'El calculo aprobado no concilia con su desglose.',1;

        INSERT dbo.PagoSimulado(IdPlan,IdConfiguracion,IdVersionTecnica,Periodo,HectareasAplicadas,TarifaAplicada,PagoBase,
            PorcentajeBonificacionCalculado,TopeBonificacionPctAplicado,PorcentajeBonificacionReconocido,
            MontoBonificacionSinTope,AjusteRedondeoBonificaciones,MontoReduccionPorTope,MontoBonificaciones,MontoBruto,
            DeduccionPlataformaPctAplicada,DeduccionPlataformaMonto,DeduccionIngenieroPctAplicada,DeduccionIngenieroMonto,
            AjusteRedondeoIngeniero,MontoTotalDeducciones,MontoNeto,FechaGeneracion)
        SELECT @IdPlan,@Configuracion,@Version,@Periodo,Area,Tarifa,Base,Porcentaje,Tope,Reconocido,SinTope,Redondeo,
            Reduccion,Bonos,Bruto,PlataformaPct,Plataforma,IngenieroPct,Ingeniero,AjusteIngeniero,Total,Neto,@Ahora FROM @Datos;
        SET @IdPago=CONVERT(INT,SCOPE_IDENTITY());
        INSERT dbo.DetallePago(IdPago,TipoDetalle,Criterio,ValorAplicado,Cantidad,PorcentajeUnitario,PorcentajeCalculado,MontoAplicado)
        SELECT @IdPago,'Bonificacion',Criterio,Valor,Cantidad,Unitario,Porcentaje,Monto FROM @Lineas;
        INSERT dbo.DetallePago(IdPago,TipoDetalle,Criterio,ValorAplicado,Cantidad,PorcentajeUnitario,PorcentajeCalculado,MontoAplicado)
        SELECT @IdPago,'AjusteTope','Tope',CONVERT(NVARCHAR(100),Tope),1,NULL,Tope,-Reduccion FROM @Datos
        UNION ALL
        SELECT @IdPago,'AjusteRedondeo','Redondeo',N'Conciliacion del desglose aprobado',1,NULL,NULL,Redondeo FROM @Datos;
        IF NOT EXISTS(SELECT 1 FROM @Datos x WHERE x.Bonos=(SELECT SUM(MontoAplicado) FROM dbo.DetallePago WHERE IdPago=@IdPago))
            THROW 53813,'El pago y sus detalles no concilian.',1;

        DECLARE @Despues NVARCHAR(MAX)=(SELECT @IdPago AS IdPago,@IdPlan AS IdPlan,@Propiedad AS IdPropiedad,
            @Version AS IdVersionTecnica,@Configuracion AS IdConfiguracion,@Periodo AS Periodo FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
        INSERT dbo.RegistroAuditoria(IdCuentaAcceso,Accion,TipoEntidadAfectada,IdentificadorAfectado,ValorNuevo,FechaHora)
        VALUES(@IdCuentaAdministrador,N'GenerarPagoMensual',N'Propiedad',@Propiedad,@Despues,@Ahora);
        IF @Inicial=0 COMMIT TRANSACTION;
        SELECT @IdPlan AS IdPlan,@IdPago AS IdPago,@Periodo AS Periodo,CONVERT(BIT,1) AS Creado;
    END TRY
    BEGIN CATCH
        IF @Inicial=0 AND XACT_STATE()<>0 ROLLBACK TRANSACTION;
        ELSE IF @Inicial>0 AND XACT_STATE()=1 ROLLBACK TRANSACTION MensualidadPlan;
        THROW;
    END CATCH;
END;
GO
