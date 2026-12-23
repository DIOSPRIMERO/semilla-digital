namespace FE_PSA.Web.Models.Visitas;

public record VisitaViewModel(
    string FincaId, string Finca, string Ubicacion, decimal Hectareas,
    string Origen, string Estado, string Categoria, string Icono, bool PorAceptar = false,
    int IdAsignacion = 0);

public record FiltroVisitasViewModel(string Valor, string Etiqueta);

public record MisVisitasViewModel(
    string EstadoSeleccionado,
    IReadOnlyList<FiltroVisitasViewModel> Filtros,
    IReadOnlyList<VisitaViewModel> Visitas);
