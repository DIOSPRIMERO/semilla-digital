using DataAccess.Dao;
using DataAccess.Mappers;
using DTO;

namespace DataAccess.Crud;

public sealed class PagoMensualCrud
{
    private readonly PagoMensualMapper _mapper = new();

    public IReadOnlyList<int> Planes(int cuenta, DateOnly periodo) => SqlDao.GetInstance()
        .ExecuteStoredProcedureWithQuery(_mapper.Planes(cuenta, periodo)).Select(fila => (int)fila["IdPlan"]).ToList();

    public PagoMensualRegistrado Generar(int cuenta, int plan, DateOnly periodo) => _mapper.Leer(SqlDao.GetInstance()
        .ExecuteStoredProcedureWithQuery(_mapper.Generar(cuenta, plan, periodo)).Single());
}
