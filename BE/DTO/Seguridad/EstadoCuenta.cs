namespace DTO
{
    // mismos valores que el check de CuentaAcceso
    public static class EstadoCuenta
    {
        public const string PendienteVerificacion = "PendienteVerificacion";
        // ingeniero con el correo verificado, esperando aprobación
        // necesita la propuesta 04 en la base
        public const string PendienteAprobacion = "PendienteAprobacion";
        public const string Activa = "Activa";
        public const string Inactiva = "Inactiva";
    }
}
