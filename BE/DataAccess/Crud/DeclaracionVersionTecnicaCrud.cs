using DataAccess.Mappers;
using DTO;

namespace DataAccess.Crud;

public class DeclaracionVersionTecnicaCrud : CrudFactory
{
    private readonly DeclaracionVersionTecnicaMapper _mapper = new();

    public VersionTecnicaResultado Guardar(int cuenta, VersionTecnicaRequest datos)
    {
        var filas = _sqldao.ExecuteStoredProcedureWithQuery(_mapper.GetGuardarStatement(cuenta, datos));
        if (filas.Count != 1)
            throw new InvalidOperationException("El procedimiento debe devolver una sola versión técnica.");
        return (VersionTecnicaResultado)_mapper.BuildObject(filas[0]);
    }

    public List<VersionTecnicaResultado> Historial(int cuenta, int propiedad)
    {
        var filas = _sqldao.ExecuteStoredProcedureWithQuery(_mapper.GetHistorialStatement(cuenta, propiedad));
        return _mapper.BuildObjects(filas).Cast<VersionTecnicaResultado>().ToList();
    }

    // Las operaciones requieren identidad y contexto; no se exponen mediante CRUD genérico.
    public override void Create(BaseClass dto) => throw new NotSupportedException();
    public override void Update(BaseClass dto) => throw new NotSupportedException();
    public override void Delete(BaseClass dto) => throw new NotSupportedException();
    public override List<T> RetrieveAll<T>() => throw new NotSupportedException();
    public override T RetrieveById<T>(int pId) => throw new NotSupportedException();
}
