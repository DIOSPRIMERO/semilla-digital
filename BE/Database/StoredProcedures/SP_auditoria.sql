/* =====================================================================
   Bitacora de acciones relevantes (PBI 41)

   La bitacora es dbo.RegistroAuditoria. Este script agrega:
     - IdRol: el rol que tenia la cuenta cuando ocurrio la accion (CA1).
       Lo llena TR_RegistroAuditoria_Rol al insertar, asi los procedimientos
       que ya auditan no cambian, y un cambio de rol posterior no altera
       los registros anteriores.
     - TR_RegistroAuditoria_Inmutable: ningun registro se puede modificar
       ni eliminar (CA3). La unica actualizacion permitida es completar
       un IdRol vacio, que es lo que hace el trigger anterior.

   Se puede ejecutar varias veces.
   Error 52201: intento de modificar o eliminar un registro de auditoria.
   ===================================================================== */

/* ---------------------------------------------------------------------
   Columna IdRol
   --------------------------------------------------------------------- */
IF COL_LENGTH('dbo.RegistroAuditoria', 'IdRol') IS NULL
    ALTER TABLE dbo.RegistroAuditoria ADD IdRol INT NULL;
GO

IF OBJECT_ID('dbo.FK_RegistroAuditoria_Rol', 'F') IS NULL
    ALTER TABLE dbo.RegistroAuditoria WITH CHECK
        ADD CONSTRAINT FK_RegistroAuditoria_Rol FOREIGN KEY (IdRol) REFERENCES dbo.Rol (Id);
GO

/* ---------------------------------------------------------------------
   Inmutabilidad (CA3)
   Solo deja completar un IdRol que estaba vacio; cualquier otro cambio
   o un borrado se rechaza y revierte la transaccion.
   --------------------------------------------------------------------- */
CREATE OR ALTER TRIGGER dbo.TR_RegistroAuditoria_Inmutable
ON dbo.RegistroAuditoria
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;

    -- DELETE: hay filas en deleted y ninguna en inserted
    IF NOT EXISTS (SELECT 1 FROM inserted) AND EXISTS (SELECT 1 FROM deleted)
        THROW 52201, 'Los registros de auditoria no se pueden modificar ni eliminar.', 1;

    -- UPDATE permitido: solo IdRol, de NULL a un valor
    IF EXISTS
    (
        SELECT 1
        FROM inserted AS i
        JOIN deleted AS d ON d.Id = i.Id
        WHERE d.IdRol IS NOT NULL
           OR i.IdRol IS NULL
           OR i.IdCuentaAcceso <> d.IdCuentaAcceso
           OR i.Accion <> d.Accion
           OR i.TipoEntidadAfectada <> d.TipoEntidadAfectada
           OR ISNULL(i.IdentificadorAfectado, -1) <> ISNULL(d.IdentificadorAfectado, -1)
           OR ISNULL(i.ValorAnterior, N'') <> ISNULL(d.ValorAnterior, N'')
           OR ISNULL(i.ValorNuevo, N'') <> ISNULL(d.ValorNuevo, N'')
           OR i.FechaHora <> d.FechaHora
    )
        THROW 52201, 'Los registros de auditoria no se pueden modificar ni eliminar.', 1;

    UPDATE r SET IdRol = i.IdRol
    FROM dbo.RegistroAuditoria AS r
    JOIN inserted AS i ON i.Id = r.Id
    WHERE r.IdRol IS NULL;
END;
GO

/* ---------------------------------------------------------------------
   Rol de la cuenta al registrar la accion (CA1)
   --------------------------------------------------------------------- */
CREATE OR ALTER TRIGGER dbo.TR_RegistroAuditoria_Rol
ON dbo.RegistroAuditoria
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE r SET IdRol = c.IdRol
    FROM dbo.RegistroAuditoria AS r
    JOIN inserted AS i ON i.Id = r.Id
    JOIN dbo.CuentaAcceso AS c ON c.Id = i.IdCuentaAcceso
    WHERE r.IdRol IS NULL;
END;
GO

/* ---------------------------------------------------------------------
   Registros anteriores: se completan con el rol actual de cada cuenta
   (no hay otra fuente; hasta ahora ninguna cuenta ha cambiado de rol)
   --------------------------------------------------------------------- */
UPDATE r SET IdRol = c.IdRol
FROM dbo.RegistroAuditoria AS r
JOIN dbo.CuentaAcceso AS c ON c.Id = r.IdCuentaAcceso
WHERE r.IdRol IS NULL;
GO
