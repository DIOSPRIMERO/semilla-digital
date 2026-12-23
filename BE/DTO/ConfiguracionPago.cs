namespace DTO;

public sealed class GuardarTarifaRequest
{
    public int IdConfiguracionEsperada { get; set; }
    public decimal? TarifaPorHectarea { get; set; }
}

public sealed class GuardarBonificacionesRequest
{
    public int IdConfiguracionEsperada { get; set; }
    public decimal? BonificacionBosquePrimarioPct { get; set; }
    public decimal? BonificacionBosqueSecundarioPct { get; set; }
    public decimal? BonificacionPlantacionPct { get; set; }
    public decimal? BonificacionRiosQuebradasPct { get; set; }
    public decimal? BonificacionPorNacientePct { get; set; }
    public decimal? BonificacionPendienteInclinadaPct { get; set; }
    public decimal? BonificacionPendienteMuyInclinadaPct { get; set; }
    public decimal? TopeBonificacionPct { get; set; }
}

public sealed class ConfiguracionPago : BaseClass
{
    public int IdCuentaAdministrador { get; set; }
    public decimal TarifaPorHectarea { get; set; }
    public decimal BonificacionBosquePrimarioPct { get; set; }
    public decimal BonificacionBosqueSecundarioPct { get; set; }
    public decimal BonificacionPlantacionPct { get; set; }
    public decimal BonificacionRiosQuebradasPct { get; set; }
    public decimal BonificacionPorNacientePct { get; set; }
    public decimal BonificacionPendienteInclinadaPct { get; set; }
    public decimal BonificacionPendienteMuyInclinadaPct { get; set; }
    public decimal TopeBonificacionPct { get; set; }
    public decimal DeduccionPlataformaPct { get; set; }
    public decimal DeduccionIngenieroPct { get; set; }
    public DateTime VigenciaDesde { get; set; }
    public DateTime? VigenciaHasta { get; set; }
    public DateTime FechaCreacion { get; set; }
}
