using DataAccess.Crud;
using DTO;
using Microsoft.Data.SqlClient;

namespace AppLogic
{
    // task 90: guarda y consulta las fotografías de la evaluación
    public class EvidenciaManager
    {
        // mismas reglas que las fotos de la declaración
        private const int MaximoFotos = 10;
        private const long TamanoMaximoFoto = 5 * 1024 * 1024;   // 5 MB
        private const int LargoPublicId = 500;
        private const int LargoUrl = 2048;
        private const int LargoNombreArchivo = 255;
        private const int LargoObservacion = 1000;
        private const string PrefijoCloudinary = "https://res.cloudinary.com/";
        private static readonly string[] FormatosFoto = { "jpg", "jpeg", "png" };

        public List<EvidenciaEvaluacion> RegistrarEvidencias(RegistroEvidencias datos)
        {
            if (datos == null)
                throw new Exception("Debe enviar las fotografías de la evaluación.");
            if (datos.IdVersionTecnica <= 0)
                throw new Exception("Indique la evaluación a la que pertenecen las fotografías.");
            if (datos.IdCuentaIngeniero <= 0)
                throw new Exception("Se requiere la cuenta del ingeniero.");
            if (datos.Fotos == null || datos.Fotos.Count == 0)
                throw new Exception("Adjunte al menos una fotografía.");
            if (datos.Fotos.Count > MaximoFotos)
                throw new Exception($"Se permiten hasta {MaximoFotos} fotografías por evaluación.");

            for (int i = 0; i < datos.Fotos.Count; i++)
            {
                ValidarFoto(datos.Fotos[i], $"Fotografía {i + 1}: ");
            }

            try
            {
                return new EvidenciaCrud().Registrar(datos);
            }
            catch (SqlException ex)
            {
                // los errores 51811 a 51815 ya traen un mensaje claro desde el SP
                if (ex.Number >= 51811 && ex.Number <= 51815)
                    throw new Exception(ex.Message);
                throw new Exception("No se pudieron guardar las fotografías, intente de nuevo.");
            }
        }

        public List<EvidenciaEvaluacion> ObtenerEvidencias(int idVersionTecnica, int idCuenta, int idRol)
        {
            if (idVersionTecnica <= 0)
                throw new Exception("Indique la evaluación que quiere consultar.");

            try
            {
                return new EvidenciaCrud().ObtenerPorVersion(idVersionTecnica, idCuenta, idRol);
            }
            catch (SqlException ex)
            {
                if (ex.Number >= 51811 && ex.Number <= 51815)
                    throw new Exception(ex.Message);
                throw new Exception("No se pudieron consultar las fotografías, intente de nuevo.");
            }
        }

        private static void ValidarFoto(FotoEvaluacionEntrada foto, string prefijo)
        {
            foto.PublicIdCloudinary = (foto.PublicIdCloudinary ?? string.Empty).Trim();
            foto.UrlSegura = (foto.UrlSegura ?? string.Empty).Trim();
            foto.NombreArchivo = (foto.NombreArchivo ?? string.Empty).Trim();
            foto.Formato = (foto.Formato ?? string.Empty).Trim().ToLower();
            if (string.IsNullOrWhiteSpace(foto.Observacion))
                foto.Observacion = null;
            else
                foto.Observacion = foto.Observacion.Trim();

            if (foto.PublicIdCloudinary.Length == 0 || foto.PublicIdCloudinary.Length > LargoPublicId)
                throw new Exception(prefijo + "falta el identificador de Cloudinary.");

            if (foto.NombreArchivo.Length == 0 || foto.NombreArchivo.Length > LargoNombreArchivo)
                throw new Exception(prefijo + "falta el nombre del archivo.");

            if (!foto.UrlSegura.StartsWith(PrefijoCloudinary) || foto.UrlSegura.Length > LargoUrl)
                throw new Exception(prefijo + "la URL debe ser una dirección segura de Cloudinary.");

            if (!FormatosFoto.Contains(foto.Formato))
                throw new Exception(prefijo + "el formato debe ser JPG o PNG.");

            if (foto.TamanoBytes <= 0 || foto.TamanoBytes > TamanoMaximoFoto)
                throw new Exception(prefijo + "el tamaño debe ser mayor que 0 y de máximo 5 MB.");

            if (foto.Observacion != null && foto.Observacion.Length > LargoObservacion)
                throw new Exception(prefijo + $"la observación no puede superar {LargoObservacion} caracteres.");
        }
    }
}
