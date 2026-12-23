namespace DTO;

public class DeduccionesRequest
{
    public decimal? DeduccionPlataformaPct { get; set; }
    public decimal? DeduccionIngenieroPct { get; set; }
}

public sealed class GuardarDeduccionesRequest : DeduccionesRequest
{
    public int IdConfiguracionEsperada { get; set; }
}

public sealed class DeduccionesPago : BaseClass
{
    public decimal DeduccionPlataformaPct { get; set; }
    public decimal DeduccionIngenieroPct { get; set; }
}
