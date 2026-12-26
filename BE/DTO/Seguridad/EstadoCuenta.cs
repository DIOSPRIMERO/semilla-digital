namespace DTO
{
    // mismos valores que el check de CuentaAcceso
    public static class EstadoCuenta
    {
        public const string PendienteVerificacion = "PendienteVerificacion";
        // ingeniero con el correo verificado, esperando aprobación
        public const string PendienteAprobacion = "PendienteAprobacion";
        public const string Activa = "Activa";
        public const string Inactiva = "Inactiva";
    }
}
