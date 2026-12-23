namespace FE_PSA.Web.Models.Reportes;

public record FincaEvaluadaViewModel(string Finca, string Provincia, string Canton,
    string Distrito, decimal Hectareas, DateOnly Evaluacion, bool Aprobada);

public record MesReporteViewModel(int Valor, string Nombre);

public record ReporteFincasViewModel(string Periodo, int Mes, int Anio,
    IReadOnlyList<MesReporteViewModel> Meses, IReadOnlyList<int> Anios,
    IReadOnlyList<FincaEvaluadaViewModel> Fincas)
{
    public int TotalEvaluadas => Fincas.Count;
    public int Aprobadas => Fincas.Count(finca => finca.Aprobada);
    public int Rechazadas => Fincas.Count(finca => !finca.Aprobada);
}
