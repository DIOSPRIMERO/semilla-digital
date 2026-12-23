/* =====================================================================
   Reporte financiero por ubicacion (PBI 45, tarea 135)

     Obtener reporte  -> montos pagados de un mes, por provincia, canton y
                         distrito (CA1), con filtros opcionales de ubicacion.
                         Cada fila es un distrito; los totales de canton y
                         provincia salen de sumar esas filas (CA2).
     Obtener periodos -> meses que tienen pagos registrados

   Solo lectura. El rol administrador (CA3) lo valida el API.
   Los montos salen de PagoSimulado (generacion mensual).
   La ubicacion es la de la declaracion evaluada en la version tecnica del pago.
   Errores propios: 52301 y 52302.
   ===================================================================== */

CREATE OR ALTER PROCEDURE dbo.SP_OBTENER_REPORTE_FINANCIERO
    @Anio INT,
    @Mes INT,
    @Provincia NVARCHAR(100) = NULL,
    @Canton NVARCHAR(100) = NULL,
    @Distrito NVARCHAR(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF @Anio IS NULL OR @Anio NOT BETWEEN 2000 AND 2100 OR @Mes IS NULL OR @Mes NOT BETWEEN 1 AND 12
        THROW 52301, 'Indique un mes y un anio validos.', 1;

    SELECT @Provincia = NULLIF(LTRIM(RTRIM(@Provincia)), N''),
           @Canton = NULLIF(LTRIM(RTRIM(@Canton)), N''),
           @Distrito = NULLIF(LTRIM(RTRIM(@Distrito)), N'');

    -- el filtro baja por niveles: canton requiere provincia y distrito requiere canton
    IF (@Canton IS NOT NULL AND @Provincia IS NULL) OR (@Distrito IS NOT NULL AND @Canton IS NULL)
        THROW 52302, 'Para filtrar por canton indique la provincia, y para distrito indique el canton.', 1;

    DECLARE @Periodo DATE = DATEFROMPARTS(@Anio, @Mes, 1);

    SELECT d.Provincia,
           d.Canton,
           d.Distrito,
           COUNT(DISTINCT pl.IdPropiedad) AS Fincas,
           COUNT(*) AS Pagos,
           SUM(ps.MontoBruto) AS MontoBruto,
           SUM(ps.MontoNeto) AS MontoNeto
    FROM dbo.PagoSimulado AS ps
    JOIN dbo.PlanPago AS pl ON pl.Id = ps.IdPlan
    JOIN dbo.VersionTecnica AS v ON v.Id = ps.IdVersionTecnica
    JOIN dbo.AsignacionVisita AS a ON a.Id = v.IdAsignacion
    JOIN dbo.DeclaracionDueno AS d ON d.Id = a.IdDeclaracion
    WHERE ps.Periodo = @Periodo
      AND (@Provincia IS NULL OR d.Provincia = @Provincia)
      AND (@Canton IS NULL OR d.Canton = @Canton)
      AND (@Distrito IS NULL OR d.Distrito = @Distrito)
    GROUP BY d.Provincia, d.Canton, d.Distrito
    ORDER BY d.Provincia, d.Canton, d.Distrito;
END;
GO

CREATE OR ALTER PROCEDURE dbo.SP_OBTENER_PERIODOS_REPORTE_FINANCIERO
AS
BEGIN
    SET NOCOUNT ON;

    SELECT DISTINCT YEAR(Periodo) AS Anio, MONTH(Periodo) AS Mes
    FROM dbo.PagoSimulado
    ORDER BY Anio DESC, Mes DESC;
END;
GO
