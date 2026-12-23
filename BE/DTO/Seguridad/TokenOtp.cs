namespace DTO
{
    // se guarda el hash del código, nunca el código
    public class TokenOtp : BaseClass
    {
        public int IdCuentaAcceso { get; set; }
        public string CodigoHash { get; set; } = string.Empty;
        public string Proposito { get; set; } = string.Empty;
        public DateTime FechaEmision { get; set; }
        public DateTime FechaExpiracion { get; set; }
        public bool EsUtilizado { get; set; }
    }
}
