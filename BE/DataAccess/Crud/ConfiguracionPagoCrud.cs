using DataAccess.Dao;
using DataAccess.Mappers;
using DTO;

namespace DataAccess.Crud;

public sealed class ConfiguracionPagoCrud
{
    private readonly SqlDao _dao = SqlDao.GetInstance();
    private readonly ConfiguracionPagoMapper _mapper = new();

    public ConfiguracionPago ObtenerVigente(int cuenta) => Consultar(_mapper.ObtenerVigente(cuenta));

    public ConfiguracionPago GuardarTarifa(int cuenta, GuardarTarifaRequest solicitud) =>
        Consultar(_mapper.GuardarTarifa(cuenta, solicitud));

    public ConfiguracionPago GuardarBonificaciones(int cuenta, GuardarBonificacionesRequest solicitud) =>
        Consultar(_mapper.GuardarBonificaciones(cuenta, solicitud));

    // todas las versiones, de la más vieja a la vigente
    public List<VersionConfiguracion> ObtenerHistorial(int cuenta) =>
        _dao.ExecuteStoredProcedureWithQuery(_mapper.ObtenerHistorial(cuenta)).Select(fila => new VersionConfiguracion
        {
            Configuracion = (ConfiguracionPago)_mapper.BuildObject(fila),
            NombreAdministrador = fila["NombreAdministrador"].ToString()!
        }).ToList();

    public ConfiguracionPago ObtenerParaSimulador() => Consultar(_mapper.ObtenerParaSimulador());

    private ConfiguracionPago Consultar(SqlOperation operacion) =>
        (ConfiguracionPago)_mapper.BuildObject(_dao.ExecuteStoredProcedureWithQuery(operacion).Single());
}
