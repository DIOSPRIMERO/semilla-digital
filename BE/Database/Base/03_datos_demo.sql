/* =====================================================================
   Datos de demostración. Solo para desarrollo local.

   Usa los mismos procedimientos de la aplicación, así cada finca queda
   en un estado válido y con su registro en la bitácora. Al final las fechas
   se corren hacia atrás para que el historial se vea natural.

   Todas las cuentas usan la clave Demo2026!
     admin@example.com        Administrador
     laura.campos@example.com Ingeniera forestal
     diego.araya@example.com  Ingeniero forestal
     sofia.mora@example.com   Ingeniera pendiente de aprobación
     ana.rojas@example.com    Propietaria
     luis.vargas@example.com  Propietario
     carmen.solis@example.com Propietaria
   ===================================================================== */
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF EXISTS (SELECT 1 FROM dbo.Propiedad)
    THROW 50703, 'La base ya tiene fincas. Los datos de demostración solo se cargan en una base nueva.', 1;
GO

DECLARE @Clave VARCHAR(512) = '$2b$11$ZYsL4Ro1bMIMF1KVQrSnZ.f/OpOLJMt8HzcvrHd7Zk/ncudx/xNm.';   -- BCrypt de Demo2026!

INSERT dbo.CuentaAcceso (IdRol, TipoDocumento, Identificacion, Nombre, Correo, ClaveHash, Estado, FechaCreacion) VALUES
    (3, 'Cedula', N'900000001', N'Marcela Pérez',  N'admin@example.com',        @Clave, 'Activa', DATEADD(DAY, -150, SYSUTCDATETIME())),
    (2, 'Cedula', N'900000002', N'Laura Campos',   N'laura.campos@example.com', @Clave, 'Activa', DATEADD(DAY, -148, SYSUTCDATETIME())),
    (2, 'Cedula', N'900000003', N'Diego Araya',    N'diego.araya@example.com',  @Clave, 'Activa', DATEADD(DAY, -147, SYSUTCDATETIME())),
    (2, 'DIMEX',  N'15581234567', N'Sofía Mora',   N'sofia.mora@example.com',   @Clave, 'PendienteAprobacion', DATEADD(DAY, -2, SYSUTCDATETIME())),
    (1, 'Cedula', N'900000005', N'Ana Rojas',      N'ana.rojas@example.com',    @Clave, 'Activa', DATEADD(DAY, -140, SYSUTCDATETIME())),
    (1, 'Cedula', N'900000006', N'Luis Vargas',    N'luis.vargas@example.com',  @Clave, 'Activa', DATEADD(DAY, -138, SYSUTCDATETIME())),
    (1, 'Pasaporte', N'C01234567', N'Carmen Solís', N'carmen.solis@example.com', @Clave, 'Activa', DATEADD(DAY, -90, SYSUTCDATETIME()));

-- dos versiones de los parámetros, para que el historial de cambios tenga datos
DECLARE @Admin INT = (SELECT Id FROM dbo.CuentaAcceso WHERE Correo = N'admin@example.com');
DECLARE @Inicio DATETIME2(3) = DATEADD(DAY, -145, SYSUTCDATETIME());
DECLARE @Cambio DATETIME2(3) = DATEADD(DAY, -130, SYSUTCDATETIME());
INSERT dbo.ConfiguracionPago (IdCuentaAdministrador, TarifaPorHectarea, BonificacionBosquePrimarioPct, BonificacionBosqueSecundarioPct,
    BonificacionPlantacionPct, BonificacionRiosQuebradasPct, BonificacionPorNacientePct, BonificacionPendienteInclinadaPct,
    BonificacionPendienteMuyInclinadaPct, TopeBonificacionPct, DeduccionPlataformaPct, DeduccionIngenieroPct,
    VigenciaDesde, VigenciaHasta, FechaCreacion) VALUES
    (@Admin, 48000, 30, 20, 10, 10, 5, 10, 20, 35, 5, 2, @Inicio, @Cambio, @Inicio),
    (@Admin, 50000, 30, 20, 10, 10, 5, 10, 20, 40, 5, 3, @Cambio, NULL, @Cambio);
GO

/* ---------------------------------------------------------------------
   Pasos que se repiten por finca
   --------------------------------------------------------------------- */
CREATE PROCEDURE #RegistrarFinca
    @Correo NVARCHAR(254), @Nombre NVARCHAR(100), @Hectareas DECIMAL(12,4), @Latitud DECIMAL(9,6), @Longitud DECIMAL(9,6),
    @Direccion NVARCHAR(300), @Provincia NVARCHAR(100), @Canton NVARCHAR(100), @Distrito NVARCHAR(100),
    @Pendiente VARCHAR(30), @Rios BIT, @Nacientes INT, @Vegetacion VARCHAR(40), @Uso NVARCHAR(100),
    @Comentario NVARCHAR(1000), @IdPropiedad INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Dueno INT = (SELECT Id FROM dbo.CuentaAcceso WHERE Correo = @Correo);
    EXEC dbo.SP_ENVIAR_DECLARACION_PROPIEDAD @IdCuentaDueno = @Dueno, @Hectareas = @Hectareas, @Latitud = @Latitud, @Longitud = @Longitud,
        @Direccion = @Direccion, @Provincia = @Provincia, @Canton = @Canton, @Distrito = @Distrito, @PendienteDeclarada = @Pendiente,
        @TieneRiosQuebradas = @Rios, @CantidadNacientes = @Nacientes, @TipoVegetacion = @Vegetacion, @UsoSuelo = @Uso,
        @ComentarioDueno = @Comentario, @Nombre = @Nombre, @IdPropiedadResultado = @IdPropiedad OUTPUT, @MostrarResultado = 0;
END;
GO

CREATE PROCEDURE #EvaluarFinca
    @IdPropiedad INT, @CorreoIngeniero NVARCHAR(254), @Observaciones NVARCHAR(2000), @Resultado NVARCHAR(15) = NULL,
    @Motivo NVARCHAR(1000) = NULL, @CalculoJson NVARCHAR(MAX) = NULL, @Hectareas DECIMAL(12,4) = NULL,
    @Pendiente NVARCHAR(30) = NULL, @Vegetacion NVARCHAR(40) = NULL, @IdVersion INT = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Ingeniero INT = (SELECT Id FROM dbo.CuentaAcceso WHERE Correo = @CorreoIngeniero), @Asignacion INT, @Config INT;

    EXEC dbo.SP_TOMAR_PROPIEDAD_COLA @IdPropiedad, @Ingeniero, @Asignacion OUTPUT, 0;
    EXEC dbo.SP_GUARDAR_VERSION_TECNICA @IdCuentaIngeniero = @Ingeniero, @IdAsignacion = @Asignacion, @HectareasValidadas = @Hectareas,
        @PendienteValidada = @Pendiente, @TipoVegetacionValidada = @Vegetacion, @Observaciones = @Observaciones, @DevolverResultado = 0;
    UPDATE dbo.AsignacionVisita SET Estado = 'EnVisita', FechaVisitaReal = SYSUTCDATETIME() WHERE Id = @Asignacion;
    UPDATE dbo.Propiedad SET Estado = 'EnEvaluacion' WHERE Id = @IdPropiedad;
    SELECT @IdVersion = Id FROM dbo.VersionTecnica WHERE IdAsignacion = @Asignacion;
    IF @Resultado IS NULL RETURN;

    -- la aprobación y su cálculo van en la misma transacción, igual que en el API
    BEGIN TRANSACTION;
    EXEC dbo.SP_REGISTRAR_RESOLUCION_EVALUACION @IdAsignacion = @Asignacion, @IdCuentaIngeniero = @Ingeniero,
        @Resultado = @Resultado, @MotivoRechazo = @Motivo;
    IF @Resultado = N'Aprobada'
    BEGIN
        SELECT @Config = Id FROM dbo.ConfiguracionPago WHERE VigenciaHasta IS NULL;
        SET @CalculoJson = REPLACE(@CalculoJson, N'#CFG#', CONVERT(NVARCHAR(10), @Config));
        DECLARE @Area DECIMAL(12,4) = CONVERT(DECIMAL(12,4), JSON_VALUE(@CalculoJson, '$.HectareasAplicadas'));
        EXEC dbo.SP_GUARDAR_CALCULO_APROBACION @IdVersion, @Config, @Area, @CalculoJson;
    END;
    COMMIT TRANSACTION;
END;
GO

-- el plan empieza @Meses meses atrás; @IncluirMesActual = 0 deja pendiente el pago de este mes
CREATE PROCEDURE #ActivarPlan
    @IdPropiedad INT, @IdVersion INT, @Meses INT, @IncluirMesActual BIT
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Admin INT = (SELECT Id FROM dbo.CuentaAcceso WHERE Correo = N'admin@example.com');
    DECLARE @Hoy DATE = CONVERT(DATE, DATEADD(HOUR, -6, SYSUTCDATETIME()));
    DECLARE @Actual DATE = DATEFROMPARTS(YEAR(@Hoy), MONTH(@Hoy), 1), @Plan INT, @Pago INT, @Copia INT, @Mes INT = 1;

    EXEC dbo.SP_ACTIVAR_PLAN_APROBADO @Admin, @IdPropiedad, @IdVersion;
    SELECT @Plan = Id FROM dbo.PlanPago WHERE IdVersionTecnicaOrigen = @IdVersion;
    UPDATE dbo.PlanPago SET PrimerPeriodo = DATEADD(MONTH, -@Meses, @Actual),
        FechaActivacion = DATEADD(DAY, -8, DATEADD(MONTH, -@Meses, @Actual)) WHERE Id = @Plan;

    EXEC dbo.SP_GENERAR_PAGO_MENSUAL @Admin, @Plan, @Actual;
    SELECT @Pago = Id FROM dbo.PagoSimulado WHERE IdPlan = @Plan AND Periodo = @Actual;

    WHILE @Mes <= @Meses
    BEGIN
        INSERT dbo.PagoSimulado (IdPlan, IdConfiguracion, IdVersionTecnica, Periodo, HectareasAplicadas, TarifaAplicada, PagoBase,
            PorcentajeBonificacionCalculado, TopeBonificacionPctAplicado, PorcentajeBonificacionReconocido, MontoBonificacionSinTope,
            AjusteRedondeoBonificaciones, MontoReduccionPorTope, MontoBonificaciones, MontoBruto, DeduccionPlataformaPctAplicada,
            DeduccionPlataformaMonto, DeduccionIngenieroPctAplicada, DeduccionIngenieroMonto, AjusteRedondeoIngeniero,
            MontoTotalDeducciones, MontoNeto, FechaGeneracion)
        SELECT IdPlan, IdConfiguracion, IdVersionTecnica, DATEADD(MONTH, -@Mes, Periodo), HectareasAplicadas, TarifaAplicada, PagoBase,
            PorcentajeBonificacionCalculado, TopeBonificacionPctAplicado, PorcentajeBonificacionReconocido, MontoBonificacionSinTope,
            AjusteRedondeoBonificaciones, MontoReduccionPorTope, MontoBonificaciones, MontoBruto, DeduccionPlataformaPctAplicada,
            DeduccionPlataformaMonto, DeduccionIngenieroPctAplicada, DeduccionIngenieroMonto, AjusteRedondeoIngeniero,
            MontoTotalDeducciones, MontoNeto, DATEADD(HOUR, 12, CONVERT(DATETIME2(3), DATEADD(MONTH, -@Mes, Periodo)))
        FROM dbo.PagoSimulado WHERE Id = @Pago;
        SET @Copia = CONVERT(INT, SCOPE_IDENTITY());
        INSERT dbo.DetallePago (IdPago, TipoDetalle, Criterio, ValorAplicado, Cantidad, PorcentajeUnitario, PorcentajeCalculado, MontoAplicado)
        SELECT @Copia, TipoDetalle, Criterio, ValorAplicado, Cantidad, PorcentajeUnitario, PorcentajeCalculado, MontoAplicado
        FROM dbo.DetallePago WHERE IdPago = @Pago ORDER BY Id;
        SET @Mes += 1;
    END;

    IF @IncluirMesActual = 0
    BEGIN
        DELETE dbo.DetallePago WHERE IdPago = @Pago;
        DELETE dbo.PagoSimulado WHERE Id = @Pago;
    END;
END;
GO

/* ---------------------------------------------------------------------
   Fincas
   --------------------------------------------------------------------- */
DECLARE @Finca INT, @Version INT, @Admin INT, @Diego INT, @Laura INT, @Asignacion INT;
SELECT @Admin = Id FROM dbo.CuentaAcceso WHERE Correo = N'admin@example.com';
SELECT @Diego = Id FROM dbo.CuentaAcceso WHERE Correo = N'diego.araya@example.com';
SELECT @Laura = Id FROM dbo.CuentaAcceso WHERE Correo = N'laura.campos@example.com';

-- 1. activa, con tres meses pagados y el mes actual
EXEC #RegistrarFinca N'ana.rojas@example.com', N'La Esperanza', 11.5, 9.373500, -83.703900, N'2 km al este de la plaza de deportes',
    N'San José', N'Pérez Zeledón', N'San Isidro de El General', 'Plana', 1, 1, 'BosqueSecundario', N'Conservación',
    N'Finca con acceso por camino lastrado.', @Finca OUTPUT;
EXEC #EvaluarFinca @IdPropiedad = @Finca, @CorreoIngeniero = N'laura.campos@example.com',
    @Observaciones = N'Se observó bosque primario en la zona alta y una pendiente mayor a la declarada.', @Pendiente = N'Inclinada',
    @Vegetacion = N'BosquePrimario', @Resultado = N'Aprobada', @IdVersion = @Version OUTPUT,
    @CalculoJson = N'{"IdConfiguracionPago":#CFG#,"HectareasAplicadas":11.5,"TarifaAplicada":50000,"PagoBase":575000.0,"Bonificaciones":{"Vegetacion":{"Cantidad":1,"PorcentajeUnitario":30,"Porcentaje":30,"Monto":172500.00},"RiosQuebradas":{"Cantidad":1,"PorcentajeUnitario":10,"Porcentaje":10,"Monto":57500.00},"Nacientes":{"Cantidad":1,"PorcentajeUnitario":5,"Porcentaje":5,"Monto":28750.00},"Pendiente":{"Cantidad":1,"PorcentajeUnitario":10,"Porcentaje":10,"Monto":57500.00},"PorcentajeCalculado":55,"TopePct":40,"PorcentajeReconocido":40,"MontoSinTope":316250.00,"MontoReconocido":230000.00,"MontoReduccionPorTope":86250.00,"AjusteRedondeo":0.00},"Deducciones":{"MontoBruto":805000.00,"PlataformaPct":5,"IngenieroPct":3,"MontoPlataforma":40250.00,"MontoIngeniero":24150.00,"AjusteRedondeoIngeniero":0.00,"MontoTotalDeducciones":64400.00,"MontoNeto":740600.00}}';
EXEC #ActivarPlan @Finca, @Version, 3, 1;

-- 2. activa, con el pago de este mes pendiente de generar
EXEC #RegistrarFinca N'luis.vargas@example.com', N'El Roble', 8, 10.452600, -84.005800, N'500 m al sur del puente sobre el río Sarapiquí',
    N'Heredia', N'Sarapiquí', N'Puerto Viejo', 'Plana', 1, 0, 'BosqueSecundario', N'Conservación', NULL, @Finca OUTPUT;
EXEC #EvaluarFinca @IdPropiedad = @Finca, @CorreoIngeniero = N'diego.araya@example.com',
    @Observaciones = N'Los datos coinciden con lo declarado.', @Resultado = N'Aprobada', @IdVersion = @Version OUTPUT,
    @CalculoJson = N'{"IdConfiguracionPago":#CFG#,"HectareasAplicadas":8,"TarifaAplicada":50000,"PagoBase":400000,"Bonificaciones":{"Vegetacion":{"Cantidad":1,"PorcentajeUnitario":20,"Porcentaje":20,"Monto":80000.0},"RiosQuebradas":{"Cantidad":1,"PorcentajeUnitario":10,"Porcentaje":10,"Monto":40000.0},"Nacientes":{"Cantidad":0,"PorcentajeUnitario":5,"Porcentaje":0,"Monto":0},"Pendiente":{"Cantidad":1,"PorcentajeUnitario":0,"Porcentaje":0,"Monto":0},"PorcentajeCalculado":30,"TopePct":40,"PorcentajeReconocido":30,"MontoSinTope":120000.0,"MontoReconocido":120000.0,"MontoReduccionPorTope":0.0,"AjusteRedondeo":0.0},"Deducciones":{"MontoBruto":520000.0,"PlataformaPct":5,"IngenieroPct":3,"MontoPlataforma":26000.00,"MontoIngeniero":15600.00,"AjusteRedondeoIngeniero":0.00,"MontoTotalDeducciones":41600.00,"MontoNeto":478400.00}}';
EXEC #ActivarPlan @Finca, @Version, 2, 0;

-- 3. aprobada, espera que el administrador active el plan
EXEC #RegistrarFinca N'ana.rojas@example.com', N'Río Claro', 7.5, 8.855300, -83.471400, N'Frente a la escuela de Sierpe',
    N'Puntarenas', N'Osa', N'Sierpe', 'MuyInclinada', 0, 2, 'Plantacion', N'Conservación', N'Plantación de cedro de ocho años.', @Finca OUTPUT;
EXEC #EvaluarFinca @IdPropiedad = @Finca, @CorreoIngeniero = N'laura.campos@example.com',
    @Observaciones = N'Plantación en buen estado y dos nacientes protegidas.', @Resultado = N'Aprobada',
    @CalculoJson = N'{"IdConfiguracionPago":#CFG#,"HectareasAplicadas":7.5,"TarifaAplicada":50000,"PagoBase":375000.0,"Bonificaciones":{"Vegetacion":{"Cantidad":1,"PorcentajeUnitario":10,"Porcentaje":10,"Monto":37500.00},"RiosQuebradas":{"Cantidad":1,"PorcentajeUnitario":0,"Porcentaje":0,"Monto":0.0},"Nacientes":{"Cantidad":2,"PorcentajeUnitario":5,"Porcentaje":10,"Monto":37500.00},"Pendiente":{"Cantidad":1,"PorcentajeUnitario":20,"Porcentaje":20,"Monto":75000.00},"PorcentajeCalculado":40,"TopePct":40,"PorcentajeReconocido":40,"MontoSinTope":150000.00,"MontoReconocido":150000.00,"MontoReduccionPorTope":0.00,"AjusteRedondeo":0.00},"Deducciones":{"MontoBruto":525000.00,"PlataformaPct":5,"IngenieroPct":3,"MontoPlataforma":26250.00,"MontoIngeniero":15750.00,"AjusteRedondeoIngeniero":0.00,"MontoTotalDeducciones":42000.00,"MontoNeto":483000.00}}';

-- 4. rechazada, el propietario puede corregirla y reenviarla
EXEC #RegistrarFinca N'carmen.solis@example.com', N'Los Pinos', 14.8, 9.904700, -83.683100, N'200 m al norte de la escuela de Santa Cruz',
    N'Cartago', N'Turrialba', N'Santa Cruz', 'Inclinada', 1, 1, 'BosquePrimario', N'Conservación', N'Terreno cercano a la quebrada.', @Finca OUTPUT;
EXEC #EvaluarFinca @IdPropiedad = @Finca, @CorreoIngeniero = N'diego.araya@example.com', @Hectareas = 6.2,
    @Observaciones = N'Se observó potrero en más de la mitad del terreno.', @Resultado = N'Rechazada',
    @Motivo = N'La superficie con bosque es menor a la declarada. Corrija las hectáreas y vuelva a enviarla.';

-- 5. en evaluación, con un borrador guardado
EXEC #RegistrarFinca N'luis.vargas@example.com', N'San Rafael', 20, 10.144100, -85.452600, N'Contiguo al salón comunal de Mansión',
    N'Guanacaste', N'Nicoya', N'Mansión', 'Inclinada', 0, 0, 'BosqueSecundario', N'Ganadería', NULL, @Finca OUTPUT;
EXEC #EvaluarFinca @IdPropiedad = @Finca, @CorreoIngeniero = N'laura.campos@example.com', @Observaciones = N'Falta revisar el lindero norte.';

-- 6. asignada por el administrador, el ingeniero todavía no responde
EXEC #RegistrarFinca N'carmen.solis@example.com', N'La Ceiba', 12, 10.213000, -83.788700, N'3 km al norte del cruce de Guápiles',
    N'Limón', N'Pococí', N'Guápiles', 'Plana', 1, 0, 'BosqueSecundario', N'Agricultura', NULL, @Finca OUTPUT;
EXEC dbo.SP_ASIGNAR_PROPIEDAD_INGENIERO @IdPropiedad = @Finca, @IdCuentaIngeniero = @Diego, @IdCuentaAdministrador = @Admin,
    @IdAsignacionResultado = @Asignacion OUTPUT, @MostrarResultado = 0;

-- 7. tomada de la cola, lista para visitar
EXEC #RegistrarFinca N'ana.rojas@example.com', N'El Nance', 5.2, 10.323800, -84.427300, N'800 m al oeste de la iglesia de Florencia',
    N'Alajuela', N'San Carlos', N'Florencia', 'Plana', 0, 1, 'BosqueSecundario', N'Ganadería', NULL, @Finca OUTPUT;
EXEC dbo.SP_TOMAR_PROPIEDAD_COLA @Finca, @Laura, @Asignacion OUTPUT, 0;

-- 8 y 9. en la cola
EXEC #RegistrarFinca N'luis.vargas@example.com', N'Monteverde Norte', 9.75, 10.460000, -84.260000, N'Entrada por el asentamiento de Pital',
    N'Alajuela', N'San Carlos', N'Pital', 'Inclinada', 1, 2, 'BosquePrimario', N'Conservación', N'Colinda con una zona protegida.', @Finca OUTPUT;
EXEC #RegistrarFinca N'carmen.solis@example.com', N'Las Palmas', 6.4, 8.960000, -83.460000, N'Costado sur del aeródromo de Palmar',
    N'Puntarenas', N'Osa', N'Palmar', 'Plana', 0, 0, 'Plantacion', N'Agricultura', NULL, @Finca OUTPUT;

-- fotos de ejemplo, ya subidas a Cloudinary (carpeta psa/fincas)
DECLARE @Archivos TABLE (Clave VARCHAR(20) PRIMARY KEY, PublicId NVARCHAR(500), Url NVARCHAR(2048), Bytes BIGINT);
INSERT @Archivos VALUES
    ('quebrada', N'psa/fincas/fnrm4jozdy1onjtxgieb', N'https://res.cloudinary.com/cmg5ms53/image/upload/v1798093308/psa/fincas/fnrm4jozdy1onjtxgieb.jpg', 97479),
    ('bosque', N'psa/fincas/eqxevg21zpjzj41rttft', N'https://res.cloudinary.com/cmg5ms53/image/upload/v1798093309/psa/fincas/eqxevg21zpjzj41rttft.jpg', 216419),
    ('lindero', N'psa/fincas/ru8r92vxoqvnxosf9eg3', N'https://res.cloudinary.com/cmg5ms53/image/upload/v1798093309/psa/fincas/ru8r92vxoqvnxosf9eg3.jpg', 205541);

INSERT dbo.FotoDeclaracion (IdDeclaracion, NumeroFoto, PublicIdCloudinary, UrlSegura, NombreArchivo, Formato, TamanoBytes)
SELECT d.Id, f.NumeroFoto, a.PublicId, a.Url, f.Nombre, 'jpg', a.Bytes
FROM (VALUES (N'La Esperanza', 1, 'quebrada', N'quebrada.jpg'),
             (N'La Esperanza', 2, 'bosque', N'bosque.jpg'),
             (N'La Esperanza', 3, 'lindero', N'lindero.jpg'),
             (N'El Roble', 1, 'quebrada', N'rio.jpg'),
             (N'Los Pinos', 1, 'bosque', N'entrada.jpg'),
             (N'Los Pinos', 2, 'quebrada', N'quebrada.jpg'),
             (N'San Rafael', 1, 'lindero', N'lindero-norte.jpg'),
             (N'El Nance', 1, 'bosque', N'bosque.jpg'),
             (N'Monteverde Norte', 1, 'quebrada', N'naciente.jpg'),
             (N'Monteverde Norte', 2, 'lindero', N'lindero.jpg')
     ) AS f(Finca, NumeroFoto, Clave, Nombre)
JOIN @Archivos AS a ON a.Clave = f.Clave
JOIN dbo.Propiedad AS p ON p.Nombre = f.Finca
JOIN dbo.DeclaracionDueno AS d ON d.IdPropiedad = p.Id;

INSERT dbo.Evidencia (IdVersionTecnica, TipoEvidencia, PublicIdCloudinary, UrlSegura, NombreArchivo, Formato, TamanoBytes, Observacion)
SELECT v.Id, 'Fotografia', a.PublicId, a.Url, f.Nombre, 'jpg', a.Bytes, f.Observacion
FROM (VALUES (N'La Esperanza', 'bosque', N'zona-alta.jpg', N'Bosque primario en la zona alta'),
             (N'La Esperanza', 'quebrada', N'quebrada-visita.jpg', N'Quebrada dentro del terreno'),
             (N'Los Pinos', 'lindero', N'lindero-visita.jpg', N'Lindero sin cobertura de bosque')
     ) AS f(Finca, Clave, Nombre, Observacion)
JOIN @Archivos AS a ON a.Clave = f.Clave
JOIN dbo.Propiedad AS p ON p.Nombre = f.Finca
JOIN dbo.DeclaracionDueno AS d ON d.IdPropiedad = p.Id
JOIN dbo.AsignacionVisita AS s ON s.IdDeclaracion = d.Id
JOIN dbo.VersionTecnica AS v ON v.IdAsignacion = s.Id;
GO

/* ---------------------------------------------------------------------
   Fechas: cada finca se corre hacia atrás los días indicados.
   La bitácora no se puede modificar, por eso el disparador se desactiva
   solo durante este paso.
   --------------------------------------------------------------------- */
DISABLE TRIGGER dbo.TR_RegistroAuditoria_Inmutable ON dbo.RegistroAuditoria;
GO
BEGIN TRANSACTION;
DECLARE @Dias TABLE (IdPropiedad INT PRIMARY KEY, Dias INT);
INSERT @Dias SELECT p.Id, x.Dias FROM dbo.Propiedad AS p
JOIN (VALUES (N'La Esperanza',128),(N'El Roble',95),(N'Río Claro',20),(N'Los Pinos',16),(N'San Rafael',11),
             (N'La Ceiba',6),(N'El Nance',5),(N'Monteverde Norte',3),(N'Las Palmas',1)) AS x(Nombre, Dias) ON x.Nombre = p.Nombre;

-- declaración el primer día, visita al segundo y decisión al tercero
UPDATE p SET FechaRegistro = DATEADD(DAY, -x.Dias, p.FechaRegistro) FROM dbo.Propiedad AS p JOIN @Dias AS x ON x.IdPropiedad = p.Id;
UPDATE d SET FechaEnvio = DATEADD(DAY, -x.Dias, d.FechaEnvio) FROM dbo.DeclaracionDueno AS d JOIN @Dias AS x ON x.IdPropiedad = d.IdPropiedad;
UPDATE f SET FechaCarga = d.FechaEnvio FROM dbo.FotoDeclaracion AS f JOIN dbo.DeclaracionDueno AS d ON d.Id = f.IdDeclaracion;
UPDATE a SET FechaAsignacion = DATEADD(DAY, 1 - x.Dias, a.FechaAsignacion), FechaRespuesta = DATEADD(DAY, 1 - x.Dias, a.FechaRespuesta),
    FechaVisitaReal = DATEADD(DAY, 2 - x.Dias, a.FechaVisitaReal)
FROM dbo.AsignacionVisita AS a JOIN dbo.DeclaracionDueno AS d ON d.Id = a.IdDeclaracion JOIN @Dias AS x ON x.IdPropiedad = d.IdPropiedad;
UPDATE v SET FechaEvaluacion = DATEADD(DAY, 2 - x.Dias, v.FechaEvaluacion)
FROM dbo.VersionTecnica AS v JOIN dbo.AsignacionVisita AS a ON a.Id = v.IdAsignacion
JOIN dbo.DeclaracionDueno AS d ON d.Id = a.IdDeclaracion JOIN @Dias AS x ON x.IdPropiedad = d.IdPropiedad;
UPDATE e SET FechaCarga = v.FechaEvaluacion FROM dbo.Evidencia AS e JOIN dbo.VersionTecnica AS v ON v.Id = e.IdVersionTecnica;

UPDATE r SET FechaHora = DATEADD(DAY, y.Corrimiento, r.FechaHora)
FROM dbo.RegistroAuditoria AS r
CROSS APPLY (
    SELECT -x.Dias AS Corrimiento FROM dbo.DeclaracionDueno AS d JOIN @Dias AS x ON x.IdPropiedad = d.IdPropiedad
    WHERE r.TipoEntidadAfectada = N'DeclaracionDueno' AND d.Id = r.IdentificadorAfectado
    UNION ALL
    SELECT 1 - x.Dias FROM dbo.AsignacionVisita AS a JOIN dbo.DeclaracionDueno AS d ON d.Id = a.IdDeclaracion
    JOIN @Dias AS x ON x.IdPropiedad = d.IdPropiedad
    WHERE r.TipoEntidadAfectada = N'AsignacionVisita' AND a.Id = r.IdentificadorAfectado
    UNION ALL
    SELECT 2 - x.Dias FROM dbo.VersionTecnica AS v JOIN dbo.AsignacionVisita AS a ON a.Id = v.IdAsignacion
    JOIN dbo.DeclaracionDueno AS d ON d.Id = a.IdDeclaracion JOIN @Dias AS x ON x.IdPropiedad = d.IdPropiedad
    WHERE r.TipoEntidadAfectada = N'VersionTecnica' AND v.Id = r.IdentificadorAfectado
    UNION ALL
    SELECT 3 - x.Dias FROM @Dias AS x
    WHERE r.TipoEntidadAfectada = N'Propiedad' AND x.IdPropiedad = r.IdentificadorAfectado AND r.Accion = N'ActivarPlanPago'
) AS y;

-- el pago que se dejó pendiente tampoco debe aparecer en la bitácora
DECLARE @Hoy DATE = CONVERT(DATE, DATEADD(HOUR, -6, SYSUTCDATETIME()));
DELETE r FROM dbo.RegistroAuditoria AS r
WHERE r.Accion = N'GenerarPagoMensual' AND NOT EXISTS (
    SELECT 1 FROM dbo.PagoSimulado AS pago JOIN dbo.PlanPago AS pl ON pl.Id = pago.IdPlan
    WHERE pl.IdPropiedad = r.IdentificadorAfectado AND pago.Periodo = DATEFROMPARTS(YEAR(@Hoy), MONTH(@Hoy), 1));
COMMIT TRANSACTION;
GO
ENABLE TRIGGER dbo.TR_RegistroAuditoria_Inmutable ON dbo.RegistroAuditoria;
GO
DROP PROCEDURE #RegistrarFinca;
DROP PROCEDURE #EvaluarFinca;
DROP PROCEDURE #ActivarPlan;
GO
PRINT 'Datos de demostración listos.';
GO
