namespace FE_PSA.Web.Models.Fincas;

public record FincaPendienteViewModel(string Id, string Nombre, string Provincia, string Canton,
    string Distrito, decimal Hectareas, DateOnly Registro);

public record ColaFincasViewModel(IReadOnlyList<FincaPendienteViewModel> Fincas, int TotalReferencia);
