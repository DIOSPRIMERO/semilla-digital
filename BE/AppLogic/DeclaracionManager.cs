using DataAccess.Crud;
using DTO;
using Microsoft.Data.SqlClient;

namespace AppLogic
{
    // envío y reenvío de la declaración de una finca
    public class DeclaracionManager : IDeclaracionManager
    {
        // límites de Costa Rica: los mismos del formulario (REGISTRO_LIMITES)
        private const decimal LatitudMinima = 8.0m;
        private const decimal LatitudMaxima = 11.3m;
        private const decimal LongitudMinima = -86.0m;
        private const decimal LongitudMaxima = -82.5m;

        // largos máximos de las columnas de DeclaracionDueno
        private const decimal HectareasMaximas = 99999999.9999m;   // DECIMAL(12,4)
        private const int LargoDireccion = 300;
        private const int LargoTerritorio = 100;
        private const int LargoPendiente = 30;
        private const int LargoVegetacion = 40;
        private const int LargoVegetacionOtra = 200;
        private const int LargoUsoSuelo = 100;
        private const int LargoComentario = 1000;

        // fotos: mismas reglas del formulario; los largos son los de FotoDeclaracion
        private const int MaximoFotos = 10;
        private const long TamanoMaximoFoto = 5 * 1024 * 1024;   // 5 MB
        private const int LargoPublicId = 500;
        private const int LargoUrl = 2048;
        private const int LargoNombreArchivo = 255;
        private const string PrefijoCloudinary = "https://res.cloudinary.com/";
        private static readonly string[] FormatosFoto = { "jpg", "jpeg", "png" };

        // códigos propuestos en #98 y #102 para el cálculo de pagos; ajustar si el equipo acuerda otros
        private static readonly string[] Pendientes = { "Plana", "Inclinada", "MuyInclinada" };
        private static readonly string[] Vegetaciones = { "BosquePrimario", "BosqueSecundario", "Plantacion", "Otra" };

        public ResultadoDeclaracion EnviarDeclaracion(DeclaracionPropiedad datos)
        {
            if (datos == null)
                throw new Exception("Debe enviar los datos de la declaración.");
            if (datos.IdCuentaDueno <= 0)
                throw new Exception("Se requiere la cuenta del propietario.");

            Normalizar(datos);
            if (datos.Nombre is not null)
                ValidarTexto(datos.Nombre, "el nombre de la finca", 100);
            ValidarUbicacion(datos);
            ValidarCaracteristicas(datos);
            ValidarFotos(datos.Fotos);

            try
            {
                return new DeclaracionCrud().Enviar(datos);
            }
            catch (SqlException ex) when (ex.Number >= 51601 && ex.Number <= 51615)
            {
                throw new Exception(TraducirError(ex));
            }
        }

        public List<DeclaracionGuardada> ObtenerDeclaraciones(int idCuentaDueno, int idPropiedad)
        {
            if (idCuentaDueno <= 0 || idPropiedad <= 0)
                throw new ArgumentException("Indique una cuenta y una finca válidas.");

            try
            {
                return new DeclaracionCrud().ObtenerDeclaraciones(idCuentaDueno, idPropiedad);
            }
            catch (SqlException ex) when (ex.Number is 51609 or 51610)
            {
                throw new ArgumentException(TraducirError(ex), ex);
            }
        }

        public List<PropiedadDueno> ListarPropiedadesDueno(int idCuentaDueno)
        {
            if (idCuentaDueno <= 0)
                throw new ArgumentException("Indique una cuenta válida.");

            try
            {
                return new DeclaracionCrud().ListarPropiedadesDueno(idCuentaDueno);
            }
            catch (SqlException ex) when (ex.Number is 51609 or 51610)
            {
                throw new ArgumentException(TraducirError(ex), ex);
            }
        }

        // null si la finca todavía no tiene una evaluación resuelta
        public ResultadoEvaluacionDueno? ObtenerResultadoEvaluacion(int idCuentaDueno, int idPropiedad)
        {
            if (idCuentaDueno <= 0 || idPropiedad <= 0)
                throw new ArgumentException("Indique una cuenta y una finca válidas.");

            try
            {
                return new DeclaracionCrud().ObtenerResultadoEvaluacion(idCuentaDueno, idPropiedad);
            }
            catch (SqlException ex) when (ex.Number is 51609 or 51610)
            {
                throw new ArgumentException(TraducirError(ex), ex);
            }
        }

        #region Validaciones

        private static void Normalizar(DeclaracionPropiedad datos)
        {
            datos.Nombre = datos.Nombre?.Trim();
            datos.Direccion = (datos.Direccion ?? string.Empty).Trim();
            datos.Provincia = (datos.Provincia ?? string.Empty).Trim();
            datos.Canton = (datos.Canton ?? string.Empty).Trim();
            datos.Distrito = (datos.Distrito ?? string.Empty).Trim();
            datos.PendienteDeclarada = (datos.PendienteDeclarada ?? string.Empty).Trim();
            datos.TipoVegetacion = (datos.TipoVegetacion ?? string.Empty).Trim();
            datos.UsoSuelo = (datos.UsoSuelo ?? string.Empty).Trim();
            datos.VegetacionOtra = string.IsNullOrWhiteSpace(datos.VegetacionOtra) ? null : datos.VegetacionOtra.Trim();
            datos.ComentarioDueno = string.IsNullOrWhiteSpace(datos.ComentarioDueno) ? null : datos.ComentarioDueno.Trim();
            datos.Fotos ??= new List<FotoDeclaracionEntrada>();

            // un elemento nulo en el arreglo (por ejemplo "fotos": [null]) se rechaza con un mensaje claro
            for (int i = 0; i < datos.Fotos.Count; i++)
            {
                if (datos.Fotos[i] == null)
                    throw new Exception($"Fotografía {i + 1}: faltan los datos de la foto.");
            }

            foreach (var foto in datos.Fotos)
            {
                foto.PublicIdCloudinary = (foto.PublicIdCloudinary ?? string.Empty).Trim();
                foto.UrlSegura = (foto.UrlSegura ?? string.Empty).Trim();
                foto.NombreArchivo = (foto.NombreArchivo ?? string.Empty).Trim();
                foto.Formato = (foto.Formato ?? string.Empty).Trim().ToLowerInvariant();
            }
        }

        // campo en minúscula con su artículo, por ejemplo "la dirección"; prefijo opcional como "Fotografía 2: "
        private static void ValidarTexto(string? valor, string campo, int largoMaximo, string prefijo = "")
        {
            if (string.IsNullOrWhiteSpace(valor))
                throw new Exception(Mensaje(prefijo, $"indique {campo}."));
            if (valor.Length > largoMaximo)
                throw new Exception(Mensaje(prefijo, $"{campo} no puede superar {largoMaximo} caracteres."));
        }

        // sin prefijo, el mensaje empieza con mayúscula
        private static string Mensaje(string prefijo, string texto)
        {
            return prefijo.Length > 0 ? prefijo + texto : char.ToUpper(texto[0]) + texto.Substring(1);
        }

        private static void ValidarUbicacion(DeclaracionPropiedad datos)
        {
            if (datos.Hectareas <= 0 || datos.Hectareas > HectareasMaximas)
                throw new Exception("Las hectáreas deben ser un número mayor que 0.");

            if (datos.Latitud < LatitudMinima || datos.Latitud > LatitudMaxima ||
                datos.Longitud < LongitudMinima || datos.Longitud > LongitudMaxima)
                throw new Exception("Las coordenadas deben estar dentro de Costa Rica.");

            ValidarTexto(datos.Direccion, "la dirección", LargoDireccion);
            ValidarTexto(datos.Provincia, "la provincia", LargoTerritorio);
            ValidarTexto(datos.Canton, "el cantón", LargoTerritorio);
            ValidarTexto(datos.Distrito, "el distrito", LargoTerritorio);
        }

        private static void ValidarCaracteristicas(DeclaracionPropiedad datos)
        {
            ValidarTexto(datos.PendienteDeclarada, "la pendiente", LargoPendiente);
            if (!Pendientes.Contains(datos.PendienteDeclarada))
                throw new Exception("La pendiente debe ser: " + string.Join(", ", Pendientes) + ".");

            ValidarTexto(datos.TipoVegetacion, "el tipo de vegetación", LargoVegetacion);
            if (!Vegetaciones.Contains(datos.TipoVegetacion))
                throw new Exception("El tipo de vegetación debe ser: " + string.Join(", ", Vegetaciones) + ".");

            if (datos.TipoVegetacion == "Otra")
                ValidarTexto(datos.VegetacionOtra, "la descripción de la vegetación", LargoVegetacionOtra);
            else if (datos.VegetacionOtra != null && datos.VegetacionOtra.Length > LargoVegetacionOtra)
                throw new Exception($"La descripción de la vegetación no puede superar {LargoVegetacionOtra} caracteres.");

            ValidarTexto(datos.UsoSuelo, "el uso de suelo", LargoUsoSuelo);

            if (datos.CantidadNacientes < 0)
                throw new Exception("La cantidad de nacientes no puede ser negativa.");

            if (datos.ComentarioDueno != null && datos.ComentarioDueno.Length > LargoComentario)
                throw new Exception($"El comentario no puede superar {LargoComentario} caracteres.");
        }

        private static void ValidarFotos(List<FotoDeclaracionEntrada> fotos)
        {
            if (fotos.Count > MaximoFotos)
                throw new Exception($"Se permiten hasta {MaximoFotos} fotografías por declaración.");

            for (int i = 0; i < fotos.Count; i++)
            {
                var foto = fotos[i];
                string prefijo = $"Fotografía {i + 1}: ";

                ValidarTexto(foto.PublicIdCloudinary, "el identificador de Cloudinary", LargoPublicId, prefijo);
                ValidarTexto(foto.NombreArchivo, "el nombre del archivo", LargoNombreArchivo, prefijo);

                if (!foto.UrlSegura.StartsWith(PrefijoCloudinary, StringComparison.OrdinalIgnoreCase) ||
                    foto.UrlSegura.Length > LargoUrl)
                    throw new Exception(prefijo + "la URL debe ser una dirección segura de Cloudinary.");

                if (!FormatosFoto.Contains(foto.Formato))
                    throw new Exception(prefijo + "el formato debe ser JPG o PNG.");

                if (foto.TamanoBytes <= 0 || foto.TamanoBytes > TamanoMaximoFoto)
                    throw new Exception(prefijo + "el tamaño debe ser mayor que 0 y de máximo 5 MB.");
            }
        }

        #endregion

        // los THROW 516xx de SP_ENVIAR_DECLARACION_PROPIEDAD
        private static string TraducirError(SqlException ex)
        {
            return ex.Number switch
            {
                51606 => $"Se permiten hasta {MaximoFotos} fotografías por declaración.",
                51609 => "Su cuenta debe estar activa y tener el rol Propietario.",
                51610 => "La finca no existe o no pertenece a su cuenta.",
                51611 => "Solo puede reenviar una finca rechazada que no esté desactivada.",
                51612 => "La finca tiene una visita técnica activa; debe resolverse antes de reenviarla.",
                51613 => "La finca tiene un plan de pago activo y no se puede reenviar.",
                _ => "No se pudo enviar la declaración: " + ex.Message
            };
        }
    }
}
