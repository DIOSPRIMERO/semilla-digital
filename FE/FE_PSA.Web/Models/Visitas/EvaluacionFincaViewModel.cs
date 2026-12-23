namespace FE_PSA.Web.Models.Visitas;

public record CampoEvaluacionViewModel(string Clave, string Etiqueta, string EtiquetaResumen,
    string? Declarado, string? Tecnico, string Tipo, IReadOnlyList<string> Opciones);

// Id = IdPropiedad; Evidencias son las fotos que ya están guardadas
public record EvaluacionFincaViewModel(string Id, string Nombre, string PasoInicial,
    IReadOnlyList<CampoEvaluacionViewModel> Campos, string Observaciones,
    IReadOnlyList<EvidenciaApi> Evidencias, int IdAsignacion, string? UltimoGuardado = null);
