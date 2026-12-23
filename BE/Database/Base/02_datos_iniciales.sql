/* =====================================================================
   Datos que el sistema necesita para arrancar: roles, permisos y catálogos.
   Se puede ejecutar varias veces.
   Los ids de los roles son fijos (1, 2 y 3): el API los usa en RequireRole.
   ===================================================================== */
SET NOCOUNT ON;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Rol)
BEGIN
    SET IDENTITY_INSERT dbo.Rol ON;
    INSERT dbo.Rol (Id, Nombre, Descripcion) VALUES
        (1, N'Propietario', N'Registra sus fincas y consulta la evaluación y los pagos.'),
        (2, N'IngenieroForestal', N'Visita las fincas, registra la evaluación técnica y decide el resultado.'),
        (3, N'Administrador', N'Administra usuarios, visitas, parámetros, pagos y reportes.');
    SET IDENTITY_INSERT dbo.Rol OFF;
END;
GO

DECLARE @Permisos TABLE (Orden INT IDENTITY(1,1), Nombre NVARCHAR(100), Descripcion NVARCHAR(250), Propietario BIT, Ingeniero BIT, Administrador BIT);
INSERT @Permisos (Nombre, Descripcion, Propietario, Ingeniero, Administrador) VALUES
    (N'RegistrarFincas',        N'Registrar fincas y reenviar las rechazadas',        1, 0, 0),
    (N'ConsultarFincasPropias', N'Consultar el estado de sus fincas y sus pagos',     1, 0, 0),
    (N'SimularPago',            N'Usar el simulador de pago',                         1, 0, 0),
    (N'TomarVisitas',           N'Ver la cola de fincas y tomar visitas',             0, 1, 0),
    (N'RegistrarEvaluacion',    N'Registrar la evaluación técnica',                   0, 1, 0),
    (N'ResolverEvaluacion',     N'Aprobar o rechazar fincas',                         0, 1, 0),
    (N'ConsultarReportePropio', N'Ver el reporte de sus fincas evaluadas',            0, 1, 0),
    (N'AsignarVisitas',         N'Asignar visitas y reasignar fincas',                0, 0, 1),
    (N'GestionarUsuarios',      N'Gestionar usuarios y roles',                        0, 0, 1),
    (N'ConfigurarSistema',      N'Configurar parámetros y catálogos',                 0, 0, 1),
    (N'GestionarPagos',         N'Activar planes y generar los pagos del mes',        0, 0, 1),
    (N'ConsultarReportes',      N'Ver los reportes financiero y de auditoría',        0, 0, 1);

INSERT dbo.Permiso (Nombre, Descripcion)
SELECT p.Nombre, p.Descripcion FROM @Permisos AS p
WHERE NOT EXISTS (SELECT 1 FROM dbo.Permiso AS x WHERE x.Nombre = p.Nombre)
ORDER BY p.Orden;

INSERT dbo.RolPermiso (IdRol, IdPermiso)
SELECT r.IdRol, x.Id
FROM @Permisos AS p
JOIN dbo.Permiso AS x ON x.Nombre = p.Nombre
CROSS APPLY (VALUES (1, p.Propietario), (2, p.Ingeniero), (3, p.Administrador)) AS r(IdRol, Tiene)
WHERE r.Tiene = 1
  AND NOT EXISTS (SELECT 1 FROM dbo.RolPermiso AS y WHERE y.IdRol = r.IdRol AND y.IdPermiso = x.Id);
GO

INSERT dbo.CatalogoItem (Catalogo, Codigo, Descripcion, EsSistema, Orden)
SELECT c.Catalogo, c.Codigo, c.Descripcion, c.EsSistema, c.Orden
FROM (VALUES
    ('Superficie', 'Plana',            N'Plana',               1, 1),
    ('Superficie', 'Inclinada',        N'Inclinada',           1, 2),
    ('Superficie', 'MuyInclinada',     N'Muy inclinada',       1, 3),
    ('Vegetacion', 'BosquePrimario',   N'Bosque primario',     1, 1),
    ('Vegetacion', 'BosqueSecundario', N'Bosque secundario',   1, 2),
    ('Vegetacion', 'Plantacion',       N'Plantación forestal', 1, 3),
    ('Vegetacion', 'Otra',             N'Otra (especifique)',  1, 4),
    ('UsoSuelo',   'USO-01',           N'Conservación',        0, 1),
    ('UsoSuelo',   'USO-02',           N'Ganadería',           0, 2),
    ('UsoSuelo',   'USO-03',           N'Agricultura',         0, 3),
    ('UsoSuelo',   'USO-04',           N'Otro',                0, 4)
) AS c(Catalogo, Codigo, Descripcion, EsSistema, Orden)
WHERE NOT EXISTS (SELECT 1 FROM dbo.CatalogoItem AS x WHERE x.Catalogo = c.Catalogo AND x.Codigo = c.Codigo);
GO
