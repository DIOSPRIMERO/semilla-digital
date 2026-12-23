using DataAccess.Mappers;
using DTO;

namespace DataAccess.Crud;

public class EvaluacionCrud : CrudFactory
{
    private readonly EvaluacionMapper _mapper = new();

    public DictamenEvaluacion Registrar(ResolucionEvaluacion datos,
        Func<DictamenEvaluacion, decimal, ConfiguracionPago, CalculoPago> calcular)
        => _sqldao.EnTransaccion(ejecutar =>
        {
            var dictamen = (DictamenEvaluacion)_mapper.BuildObject(
                ejecutar(_mapper.GetCreateStatement(datos)).Single());
            if (dictamen.Resultado != ResultadoEvaluacion.Aprobada || dictamen.Calculo is not null)
                return dictamen;

            var entradas = ejecutar(_mapper.GetEntradasCalculoStatement(dictamen.Id)).Single();
            var configuracion = (ConfiguracionPago)new ConfiguracionPagoMapper().BuildObject(entradas);
            dictamen.Calculo = calcular(dictamen, (decimal)entradas["HectareasAplicables"], configuracion);
            ejecutar(_mapper.GetGuardarCalculoStatement(dictamen.Id, dictamen.Calculo));
            return dictamen;
        });

    public DictamenEvaluacion? ObtenerPorAsignacion(int asignacion, int cuenta)
    {
        var filas = _sqldao.ExecuteStoredProcedureWithQuery(_mapper.GetConsultaStatement(asignacion, cuenta));
        if (filas.Count == 0) return null;
        if (filas.Count != 1)
            throw new InvalidOperationException("La consulta debe devolver como máximo una resolución.");
        return (DictamenEvaluacion)_mapper.BuildObject(filas[0]);
    }

    public override void Create(BaseClass dto) => throw new NotSupportedException();
    public override void Update(BaseClass dto) => throw new NotSupportedException();
    public override void Delete(BaseClass dto) => throw new NotSupportedException();
    public override List<T> RetrieveAll<T>() => throw new NotSupportedException();
    public override T RetrieveById<T>(int pId) => throw new NotSupportedException();
}
