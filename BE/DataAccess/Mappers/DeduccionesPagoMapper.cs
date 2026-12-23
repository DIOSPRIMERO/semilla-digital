using DataAccess.Dao;
using DataAccess.Mappers.Interfaces;
using DTO;

namespace DataAccess.Mappers;

internal sealed class DeduccionesPagoMapper : IObjectMapper
{
    public SqlOperation Permiso(int cuenta) =>
        ConCuenta("dbo.SP_VERIFICAR_ADMIN_CONFIGURACION_PAGO", cuenta);

    public SqlOperation Obtener(int cuenta) =>
        ConCuenta("dbo.SP_OBTENER_DEDUCCIONES_VIGENTES", cuenta);

    public SqlOperation Guardar(int cuenta, GuardarDeduccionesRequest solicitud)
    {
        var operacion = ConCuenta("dbo.SP_GUARDAR_DEDUCCIONES", cuenta);
        operacion.AddIntParam("IdConfiguracionEsperada", solicitud.IdConfiguracionEsperada);
        operacion.AddDecimalParam("DeduccionPlataformaPct", solicitud.DeduccionPlataformaPct!.Value, 38, 28);
        operacion.AddDecimalParam("DeduccionIngenieroPct", solicitud.DeduccionIngenieroPct!.Value, 38, 28);
        return operacion;
    }

    public BaseClass BuildObject(Dictionary<string, object> fila) => new DeduccionesPago
    {
        Id = (int)fila["Id"],
        DeduccionPlataformaPct = (decimal)fila["DeduccionPlataformaPct"],
        DeduccionIngenieroPct = (decimal)fila["DeduccionIngenieroPct"]
    };

    public List<BaseClass> BuildObjects(List<Dictionary<string, object>> filas) =>
        filas.Select(BuildObject).ToList();

    private static SqlOperation ConCuenta(string procedimiento, int cuenta)
    {
        var operacion = new SqlOperation { ProcedureName = procedimiento };
        operacion.AddIntParam("IdCuentaAdministrador", cuenta);
        return operacion;
    }
}
