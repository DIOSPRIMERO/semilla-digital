/* =====================================================================
   Tablas de Semilla Digital (sistema PSA)

   Se ejecuta una sola vez sobre una base vacía (lo hace instalar.sh).
   Las fechas se guardan en UTC y se muestran en hora de Costa Rica.
   ===================================================================== */
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID('dbo.CuentaAcceso', 'U') IS NOT NULL
    THROW 50701, 'La base ya tiene las tablas creadas. Este archivo es solo para la instalación inicial.', 1;
GO

/* ---------------------------------------------------------------------
   Seguridad
   --------------------------------------------------------------------- */
CREATE TABLE dbo.Rol (
    Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Rol PRIMARY KEY,
    Nombre NVARCHAR(50) NOT NULL CONSTRAINT UQ_Rol_Nombre UNIQUE,
    Descripcion NVARCHAR(250) NULL
);

CREATE TABLE dbo.Permiso (
    Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Permiso PRIMARY KEY,
    Nombre NVARCHAR(100) NOT NULL CONSTRAINT UQ_Permiso_Nombre UNIQUE,
    Descripcion NVARCHAR(250) NULL
);

CREATE TABLE dbo.RolPermiso (
    Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_RolPermiso PRIMARY KEY,
    IdRol INT NOT NULL CONSTRAINT FK_RolPermiso_Rol REFERENCES dbo.Rol(Id),
    IdPermiso INT NOT NULL CONSTRAINT FK_RolPermiso_Permiso REFERENCES dbo.Permiso(Id),
    CONSTRAINT UQ_RolPermiso_Rol_Permiso UNIQUE (IdRol, IdPermiso)
);

CREATE TABLE dbo.CuentaAcceso (
    Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CuentaAcceso PRIMARY KEY,
    IdRol INT NOT NULL CONSTRAINT FK_CuentaAcceso_Rol REFERENCES dbo.Rol(Id),
    TipoDocumento VARCHAR(20) NOT NULL CONSTRAINT DF_CuentaAcceso_TipoDocumento DEFAULT ('Cedula'),
    Identificacion NVARCHAR(30) NOT NULL CONSTRAINT UQ_CuentaAcceso_Identificacion UNIQUE,
    Nombre NVARCHAR(150) NOT NULL,
    Correo NVARCHAR(254) NOT NULL CONSTRAINT UQ_CuentaAcceso_Correo UNIQUE,
    ClaveHash VARCHAR(512) NOT NULL,
    Estado VARCHAR(30) NOT NULL CONSTRAINT DF_CuentaAcceso_Estado DEFAULT ('PendienteVerificacion'),
    FechaCreacion DATETIME2(3) NOT NULL CONSTRAINT DF_CuentaAcceso_FechaCreacion DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT CK_CuentaAcceso_TipoDocumento CHECK (TipoDocumento IN ('Cedula','DIMEX','Pasaporte')),
    CONSTRAINT CK_CuentaAcceso_Estado CHECK (Estado IN ('PendienteVerificacion','PendienteAprobacion','Activa','Inactiva')),
    CONSTRAINT CK_CuentaAcceso_Identificacion CHECK (LEN(LTRIM(RTRIM(Identificacion))) > 0),
    CONSTRAINT CK_CuentaAcceso_Nombre CHECK (LEN(LTRIM(RTRIM(Nombre))) > 0),
    CONSTRAINT CK_CuentaAcceso_Correo CHECK (LEN(LTRIM(RTRIM(Correo))) > 0),
    CONSTRAINT CK_CuentaAcceso_ClaveHash CHECK (LEN(LTRIM(RTRIM(ClaveHash))) > 0)
);

CREATE TABLE dbo.TokenOTP (
    Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TokenOTP PRIMARY KEY,
    IdCuentaAcceso INT NOT NULL CONSTRAINT FK_TokenOTP_CuentaAcceso REFERENCES dbo.CuentaAcceso(Id),
    CodigoHash VARCHAR(512) NOT NULL,
    Proposito VARCHAR(40) NOT NULL,
    FechaEmision DATETIME2(3) NOT NULL CONSTRAINT DF_TokenOTP_FechaEmision DEFAULT (SYSUTCDATETIME()),
    FechaExpiracion DATETIME2(3) NOT NULL,
    Utilizado BIT NOT NULL CONSTRAINT DF_TokenOTP_Utilizado DEFAULT (0),
    CONSTRAINT CK_TokenOTP_CodigoHash CHECK (LEN(LTRIM(RTRIM(CodigoHash))) > 0),
    CONSTRAINT CK_TokenOTP_Fechas CHECK (FechaExpiracion > FechaEmision),
    CONSTRAINT CK_TokenOTP_Proposito CHECK (Proposito IN ('VerificarRegistro','RecuperarContrasena'))
);
CREATE INDEX IX_TokenOTP_Cuenta ON dbo.TokenOTP(IdCuentaAcceso, Proposito, Utilizado);

CREATE TABLE dbo.RegistroAuditoria (
    Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_RegistroAuditoria PRIMARY KEY,
    IdCuentaAcceso INT NOT NULL CONSTRAINT FK_RegistroAuditoria_CuentaAcceso REFERENCES dbo.CuentaAcceso(Id),
    Accion NVARCHAR(100) NOT NULL,
    TipoEntidadAfectada NVARCHAR(100) NOT NULL,
    IdentificadorAfectado INT NULL,
    ValorAnterior NVARCHAR(MAX) NULL,
    ValorNuevo NVARCHAR(MAX) NULL,
    FechaHora DATETIME2(3) NOT NULL CONSTRAINT DF_RegistroAuditoria_FechaHora DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT CK_RegistroAuditoria_Accion CHECK (LEN(LTRIM(RTRIM(Accion))) > 0),
    CONSTRAINT CK_RegistroAuditoria_TipoEntidad CHECK (LEN(LTRIM(RTRIM(TipoEntidadAfectada))) > 0)
);
CREATE INDEX IX_RegistroAuditoria_FechaHora ON dbo.RegistroAuditoria(FechaHora DESC, Id DESC);
CREATE INDEX IX_RegistroAuditoria_Entidad ON dbo.RegistroAuditoria(TipoEntidadAfectada, IdentificadorAfectado);
GO

/* ---------------------------------------------------------------------
   Fincas y declaraciones del propietario
   Una finca rechazada se corrige con un envío nuevo; el anterior se conserva.
   --------------------------------------------------------------------- */
CREATE TABLE dbo.Propiedad (
    Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Propiedad PRIMARY KEY,
    IdCuentaDueno INT NOT NULL CONSTRAINT FK_Propiedad_CuentaAcceso REFERENCES dbo.CuentaAcceso(Id),
    Nombre NVARCHAR(100) NULL,
    Estado VARCHAR(30) NOT NULL CONSTRAINT DF_Propiedad_Estado DEFAULT ('PendienteEvaluacion'),
    FechaRegistro DATETIME2(3) NOT NULL CONSTRAINT DF_Propiedad_FechaRegistro DEFAULT (SYSUTCDATETIME()),
    FechaDesactivacion DATETIME2(3) NULL,
    CONSTRAINT CK_Propiedad_Estado CHECK (Estado IN
        ('PendienteEvaluacion','Asignada','EnEvaluacion','Aprobada','Rechazada','Activa','Inactiva'))
);
CREATE INDEX IX_Propiedad_Dueno ON dbo.Propiedad(IdCuentaDueno);
CREATE INDEX IX_Propiedad_Estado ON dbo.Propiedad(Estado);

CREATE TABLE dbo.DeclaracionDueno (
    Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_DeclaracionDueno PRIMARY KEY,
    IdPropiedad INT NOT NULL CONSTRAINT FK_DeclaracionDueno_Propiedad REFERENCES dbo.Propiedad(Id),
    NumeroEnvio INT NOT NULL,
    Hectareas DECIMAL(12,4) NOT NULL,
    Latitud DECIMAL(9,6) NOT NULL,
    Longitud DECIMAL(9,6) NOT NULL,
    Direccion NVARCHAR(300) NOT NULL,
    Provincia NVARCHAR(100) NOT NULL,
    Canton NVARCHAR(100) NOT NULL,
    Distrito NVARCHAR(100) NOT NULL,
    PendienteDeclarada VARCHAR(30) NOT NULL,
    TieneRiosQuebradas BIT NOT NULL,
    CantidadNacientes INT NOT NULL,
    TipoVegetacion VARCHAR(40) NOT NULL,
    VegetacionOtra NVARCHAR(200) NULL,
    UsoSuelo NVARCHAR(100) NOT NULL,
    ComentarioDueno NVARCHAR(1000) NULL,
    FechaEnvio DATETIME2(3) NOT NULL CONSTRAINT DF_DeclaracionDueno_FechaEnvio DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT UQ_DeclaracionDueno_Envio UNIQUE (IdPropiedad, NumeroEnvio),
    CONSTRAINT CK_DeclaracionDueno_NumeroEnvio CHECK (NumeroEnvio > 0),
    CONSTRAINT CK_DeclaracionDueno_Hectareas CHECK (Hectareas > 0),
    CONSTRAINT CK_DeclaracionDueno_Latitud CHECK (Latitud BETWEEN -90 AND 90),
    CONSTRAINT CK_DeclaracionDueno_Longitud CHECK (Longitud BETWEEN -180 AND 180),
    CONSTRAINT CK_DeclaracionDueno_Nacientes CHECK (CantidadNacientes >= 0)
);

CREATE TABLE dbo.FotoDeclaracion (
    Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_FotoDeclaracion PRIMARY KEY,
    IdDeclaracion INT NOT NULL CONSTRAINT FK_FotoDeclaracion_Declaracion REFERENCES dbo.DeclaracionDueno(Id),
    NumeroFoto TINYINT NOT NULL,
    PublicIdCloudinary NVARCHAR(500) NOT NULL,
    UrlSegura NVARCHAR(2048) NOT NULL,
    NombreArchivo NVARCHAR(255) NOT NULL,
    Formato VARCHAR(20) NOT NULL,
    TamanoBytes BIGINT NOT NULL,
    FechaCarga DATETIME2(3) NOT NULL CONSTRAINT DF_FotoDeclaracion_FechaCarga DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT UQ_FotoDeclaracion_Numero UNIQUE (IdDeclaracion, NumeroFoto),
    CONSTRAINT CK_FotoDeclaracion_Numero CHECK (NumeroFoto BETWEEN 1 AND 10),
    CONSTRAINT CK_FotoDeclaracion_Tamano CHECK (TamanoBytes > 0)
);
GO

/* ---------------------------------------------------------------------
   Visitas y evaluación técnica
   --------------------------------------------------------------------- */
CREATE TABLE dbo.AsignacionVisita (
    Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_AsignacionVisita PRIMARY KEY,
    IdDeclaracion INT NOT NULL CONSTRAINT FK_AsignacionVisita_Declaracion REFERENCES dbo.DeclaracionDueno(Id),
    IdCuentaIngeniero INT NOT NULL CONSTRAINT FK_AsignacionVisita_Ingeniero REFERENCES dbo.CuentaAcceso(Id),
    IdCuentaAdministrador INT NULL CONSTRAINT FK_AsignacionVisita_Administrador REFERENCES dbo.CuentaAcceso(Id),
    TipoAsignacion VARCHAR(20) NOT NULL,
    Estado VARCHAR(25) NOT NULL,
    FechaAsignacion DATETIME2(3) NOT NULL CONSTRAINT DF_AsignacionVisita_Fecha DEFAULT (SYSUTCDATETIME()),
    FechaRespuesta DATETIME2(3) NULL,
    FechaVisitaProgramada DATETIME2(3) NULL,
    FechaVisitaReal DATETIME2(3) NULL,
    MotivoCierre NVARCHAR(500) NULL,
    CONSTRAINT CK_AsignacionVisita_Tipo CHECK (TipoAsignacion IN ('Voluntaria','Administrativa')),
    CONSTRAINT CK_AsignacionVisita_Estado CHECK (Estado IN
        ('PendienteAceptacion','Aceptada','EnVisita','Completada','Declinada','Cancelada'))
);
-- una declaración solo puede tener una visita activa
CREATE UNIQUE INDEX UX_AsignacionVisita_Activa ON dbo.AsignacionVisita(IdDeclaracion)
    WHERE Estado IN ('PendienteAceptacion','Aceptada','EnVisita');
CREATE INDEX IX_AsignacionVisita_Ingeniero ON dbo.AsignacionVisita(IdCuentaIngeniero, Estado);

CREATE TABLE dbo.VersionTecnica (
    Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_VersionTecnica PRIMARY KEY,
    IdAsignacion INT NOT NULL CONSTRAINT FK_VersionTecnica_Asignacion REFERENCES dbo.AsignacionVisita(Id)
        CONSTRAINT UQ_VersionTecnica_Asignacion UNIQUE,
    HectareasValidadas DECIMAL(12,4) NULL,
    PendienteValidada VARCHAR(30) NOT NULL,
    TieneRiosQuebradasValidado BIT NOT NULL,
    CantidadNacientesValidada INT NOT NULL,
    TipoVegetacionValidada VARCHAR(40) NOT NULL,
    VegetacionOtraValidada NVARCHAR(200) NULL,
    UsoSueloValidado NVARCHAR(100) NOT NULL,
    TieneDiscrepancias BIT NOT NULL CONSTRAINT DF_VersionTecnica_Discrepancias DEFAULT (0),
    Observaciones NVARCHAR(2000) NULL,
    Resultado VARCHAR(15) NULL,
    MotivoRechazo NVARCHAR(1000) NULL,
    FechaEvaluacion DATETIME2(3) NOT NULL CONSTRAINT DF_VersionTecnica_Fecha DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT CK_VersionTecnica_Hectareas CHECK (HectareasValidadas IS NULL OR HectareasValidadas > 0),
    CONSTRAINT CK_VersionTecnica_Nacientes CHECK (CantidadNacientesValidada >= 0),
    CONSTRAINT CK_VersionTecnica_Resultado CHECK (Resultado IS NULL OR Resultado IN ('Aprobada','Rechazada')),
    CONSTRAINT CK_VersionTecnica_Motivo CHECK (Resultado IS NULL OR Resultado <> 'Rechazada' OR MotivoRechazo IS NOT NULL)
);

CREATE TABLE dbo.Evidencia (
    Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Evidencia PRIMARY KEY,
    IdVersionTecnica INT NOT NULL CONSTRAINT FK_Evidencia_VersionTecnica REFERENCES dbo.VersionTecnica(Id),
    TipoEvidencia VARCHAR(20) NOT NULL,
    PublicIdCloudinary NVARCHAR(500) NOT NULL,
    UrlSegura NVARCHAR(2048) NOT NULL,
    NombreArchivo NVARCHAR(255) NOT NULL,
    Formato VARCHAR(20) NOT NULL,
    TamanoBytes BIGINT NOT NULL,
    Observacion NVARCHAR(1000) NULL,
    FechaCarga DATETIME2(3) NOT NULL CONSTRAINT DF_Evidencia_FechaCarga DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT CK_Evidencia_Tamano CHECK (TamanoBytes > 0)
);
CREATE INDEX IX_Evidencia_Version ON dbo.Evidencia(IdVersionTecnica);
GO

/* ---------------------------------------------------------------------
   Configuración y pagos
   Cada cambio de parámetros crea una versión nueva; la vigente no tiene fecha de cierre.
   --------------------------------------------------------------------- */
CREATE TABLE dbo.ConfiguracionPago (
    Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ConfiguracionPago PRIMARY KEY,
    IdCuentaAdministrador INT NOT NULL CONSTRAINT FK_ConfiguracionPago_Cuenta REFERENCES dbo.CuentaAcceso(Id),
    TarifaPorHectarea DECIMAL(19,4) NOT NULL,
    BonificacionBosquePrimarioPct DECIMAL(7,4) NOT NULL,
    BonificacionBosqueSecundarioPct DECIMAL(7,4) NOT NULL,
    BonificacionPlantacionPct DECIMAL(7,4) NOT NULL,
    BonificacionRiosQuebradasPct DECIMAL(7,4) NOT NULL,
    BonificacionPorNacientePct DECIMAL(7,4) NOT NULL,
    BonificacionPendienteInclinadaPct DECIMAL(7,4) NOT NULL,
    BonificacionPendienteMuyInclinadaPct DECIMAL(7,4) NOT NULL,
    TopeBonificacionPct DECIMAL(7,4) NOT NULL,
    DeduccionPlataformaPct DECIMAL(7,4) NOT NULL,
    DeduccionIngenieroPct DECIMAL(7,4) NOT NULL,
    VigenciaDesde DATETIME2(3) NOT NULL,
    VigenciaHasta DATETIME2(3) NULL,
    FechaCreacion DATETIME2(3) NOT NULL CONSTRAINT DF_ConfiguracionPago_Fecha DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT CK_ConfiguracionPago_Tarifa CHECK (TarifaPorHectarea > 0),
    CONSTRAINT CK_ConfiguracionPago_Bonificaciones CHECK (
        BonificacionBosquePrimarioPct BETWEEN 0 AND 100 AND BonificacionBosqueSecundarioPct BETWEEN 0 AND 100
        AND BonificacionPlantacionPct BETWEEN 0 AND 100 AND BonificacionRiosQuebradasPct BETWEEN 0 AND 100
        AND BonificacionPorNacientePct BETWEEN 0 AND 100 AND BonificacionPendienteInclinadaPct BETWEEN 0 AND 100
        AND BonificacionPendienteMuyInclinadaPct BETWEEN 0 AND 100 AND TopeBonificacionPct BETWEEN 0 AND 100),
    CONSTRAINT CK_ConfiguracionPago_Deducciones CHECK (
        DeduccionPlataformaPct >= 0 AND DeduccionIngenieroPct >= 0
        AND DeduccionPlataformaPct + DeduccionIngenieroPct <= 100),
    CONSTRAINT CK_ConfiguracionPago_Vigencia CHECK (VigenciaHasta IS NULL OR VigenciaHasta > VigenciaDesde)
);

CREATE TABLE dbo.PlanPago (
    Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PlanPago PRIMARY KEY,
    IdPropiedad INT NOT NULL CONSTRAINT FK_PlanPago_Propiedad REFERENCES dbo.Propiedad(Id),
    Estado VARCHAR(15) NOT NULL CONSTRAINT DF_PlanPago_Estado DEFAULT ('Activo'),
    FechaGeneracion DATETIME2(3) NOT NULL CONSTRAINT DF_PlanPago_Fecha DEFAULT (SYSUTCDATETIME()),
    FechaActivacion DATE NOT NULL,
    PrimerPeriodo DATE NOT NULL,
    FechaDesactivacion DATETIME2(3) NULL,
    CONSTRAINT CK_PlanPago_Estado CHECK (Estado IN ('Activo','Inactivo')),
    CONSTRAINT CK_PlanPago_PrimerPeriodo CHECK (DAY(PrimerPeriodo) = 1)
);
CREATE UNIQUE INDEX UX_PlanPago_PropiedadActiva ON dbo.PlanPago(IdPropiedad) WHERE Estado = 'Activo';

CREATE TABLE dbo.PagoSimulado (
    Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PagoSimulado PRIMARY KEY,
    IdPlan INT NOT NULL CONSTRAINT FK_PagoSimulado_Plan REFERENCES dbo.PlanPago(Id),
    IdConfiguracion INT NOT NULL CONSTRAINT FK_PagoSimulado_Configuracion REFERENCES dbo.ConfiguracionPago(Id),
    IdVersionTecnica INT NOT NULL CONSTRAINT FK_PagoSimulado_Version REFERENCES dbo.VersionTecnica(Id),
    Periodo DATE NOT NULL,
    HectareasAplicadas DECIMAL(12,4) NOT NULL,
    TarifaAplicada DECIMAL(19,4) NOT NULL,
    PagoBase DECIMAL(19,2) NOT NULL,
    PorcentajeBonificacionCalculado DECIMAL(18,4) NOT NULL,
    TopeBonificacionPctAplicado DECIMAL(7,4) NOT NULL,
    PorcentajeBonificacionReconocido DECIMAL(7,4) NOT NULL,
    MontoBonificacionSinTope DECIMAL(19,2) NOT NULL,
    AjusteRedondeoBonificaciones DECIMAL(19,2) NOT NULL,
    MontoReduccionPorTope DECIMAL(19,2) NOT NULL,
    MontoBonificaciones DECIMAL(19,2) NOT NULL,
    MontoBruto DECIMAL(19,2) NOT NULL,
    DeduccionPlataformaPctAplicada DECIMAL(7,4) NOT NULL,
    DeduccionPlataformaMonto DECIMAL(19,2) NOT NULL,
    DeduccionIngenieroPctAplicada DECIMAL(7,4) NOT NULL,
    DeduccionIngenieroMonto DECIMAL(19,2) NOT NULL,
    AjusteRedondeoIngeniero DECIMAL(19,2) NOT NULL,
    MontoTotalDeducciones DECIMAL(19,2) NOT NULL,
    MontoNeto DECIMAL(19,2) NOT NULL,
    FechaGeneracion DATETIME2(3) NOT NULL CONSTRAINT DF_PagoSimulado_Fecha DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT UQ_PagoSimulado_Plan_Periodo UNIQUE (IdPlan, Periodo),
    CONSTRAINT CK_PagoSimulado_Periodo CHECK (DAY(Periodo) = 1),
    CONSTRAINT CK_PagoSimulado_Neto CHECK (MontoNeto >= 0 AND MontoNeto = MontoBruto - MontoTotalDeducciones)
);
CREATE INDEX IX_PagoSimulado_Periodo ON dbo.PagoSimulado(Periodo);

CREATE TABLE dbo.DetallePago (
    Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_DetallePago PRIMARY KEY,
    IdPago INT NOT NULL CONSTRAINT FK_DetallePago_Pago REFERENCES dbo.PagoSimulado(Id),
    TipoDetalle VARCHAR(20) NOT NULL,
    Criterio VARCHAR(30) NOT NULL,
    ValorAplicado NVARCHAR(100) NULL,
    Cantidad INT NOT NULL,
    PorcentajeUnitario DECIMAL(7,4) NULL,
    PorcentajeCalculado DECIMAL(18,4) NULL,
    MontoAplicado DECIMAL(19,2) NOT NULL,
    CONSTRAINT CK_DetallePago_Tipo CHECK (TipoDetalle IN ('Bonificacion','AjusteTope','AjusteRedondeo'))
);
CREATE INDEX IX_DetallePago_Pago ON dbo.DetallePago(IdPago);
GO

/* ---------------------------------------------------------------------
   Catálogos
   EsSistema = 1: el código lo usa el cálculo del pago, solo se puede activar o desactivar.
   --------------------------------------------------------------------- */
CREATE TABLE dbo.CatalogoItem (
    Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CatalogoItem PRIMARY KEY,
    Catalogo VARCHAR(20) NOT NULL,
    Codigo VARCHAR(40) NOT NULL,
    Descripcion NVARCHAR(100) NOT NULL,
    EsSistema BIT NOT NULL CONSTRAINT DF_CatalogoItem_EsSistema DEFAULT (0),
    Activo BIT NOT NULL CONSTRAINT DF_CatalogoItem_Activo DEFAULT (1),
    Orden INT NOT NULL CONSTRAINT DF_CatalogoItem_Orden DEFAULT (0),
    CONSTRAINT UQ_CatalogoItem_Codigo UNIQUE (Catalogo, Codigo),
    CONSTRAINT UQ_CatalogoItem_Descripcion UNIQUE (Catalogo, Descripcion),
    CONSTRAINT CK_CatalogoItem_Catalogo CHECK (Catalogo IN ('Superficie','Vegetacion','UsoSuelo')),
    CONSTRAINT CK_CatalogoItem_Codigo CHECK (LEN(LTRIM(RTRIM(Codigo))) > 0),
    CONSTRAINT CK_CatalogoItem_Descripcion CHECK (LEN(LTRIM(RTRIM(Descripcion))) > 0)
);
GO
