namespace FE_PSA.Web.Models
{
    public static class RolSistema
    {
        public const string Dueno = "Dueno";
        public const string Ingeniero = "Ingeniero";
        public const string Admin = "Admin";

        public static string ObtenerNombre(int rolId)
        {
            return rolId switch
            {
                1 => Dueno,
                2 => Ingeniero,
                3 => Admin,
                _ => string.Empty
            };
        }

        public static string ObtenerEtiqueta(string rol)
        {
            return rol switch
            {
                Dueno => "Dueño de finca",
                Ingeniero => "Ingeniero forestal",
                Admin => "Administrador",
                _ => string.Empty
            };
        }
    }
}