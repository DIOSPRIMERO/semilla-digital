using DataAccess.Dao;
using DataAccess.Mappers;
using DTO;

namespace DataAccess.Crud;

public sealed class DeduccionesPagoCrud
{
    private readonly SqlDao _dao = SqlDao.GetInstance();
    private readonly DeduccionesPagoMapper _mapper = new();

    public void VerificarPermiso(int cuenta) =>
        _dao.ExecuteStoredProcedure(_mapper.Permiso(cuenta));

    public DeduccionesPago Obtener(int cuenta) => Consultar(_mapper.Obtener(cuenta));

    public DeduccionesPago Guardar(int cuenta, GuardarDeduccionesRequest solicitud) =>
        Consultar(_mapper.Guardar(cuenta, solicitud));

    private DeduccionesPago Consultar(SqlOperation operacion)
    {
        var filas = _dao.ExecuteStoredProcedureWithQuery(operacion);
        return (DeduccionesPago)_mapper.BuildObject(filas.Single());
    }
}
