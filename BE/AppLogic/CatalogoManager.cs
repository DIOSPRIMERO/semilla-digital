using DataAccess.Crud;
using DTO;

namespace AppLogic
{
    public interface ICatalogoManager
    {
        List<CatalogoItem> Listar(bool soloActivos);
        CatalogoItem Guardar(int idCuenta, int? id, SolicitudCatalogoItem? solicitud);
        CatalogoItem CambiarEstado(int idCuenta, int id, bool activo);
    }

    public class CatalogoManager : ICatalogoManager
    {
        private const int LargoCodigo = 40;
        private const int LargoDescripcion = 100;   // DeclaracionDueno.UsoSuelo
        private static readonly string[] Catalogos = { "Superficie", "Vegetacion", "UsoSuelo" };

        public List<CatalogoItem> Listar(bool soloActivos) => new CatalogoCrud().Listar(soloActivos);

        public CatalogoItem Guardar(int idCuenta, int? id, SolicitudCatalogoItem? solicitud)
        {
            if (solicitud is null || !Catalogos.Contains(solicitud.Catalogo))
                throw new ArgumentException("Seleccione un catálogo válido.");

            solicitud.Codigo = (solicitud.Codigo ?? string.Empty).Trim();
            solicitud.Descripcion = (solicitud.Descripcion ?? string.Empty).Trim();
            if (solicitud.Codigo.Length == 0 || solicitud.Descripcion.Length == 0)
                throw new ArgumentException("Complete el código y la descripción.");
            if (solicitud.Codigo.Length > LargoCodigo || solicitud.Descripcion.Length > LargoDescripcion)
                throw new ArgumentException($"El código admite {LargoCodigo} caracteres y la descripción {LargoDescripcion}.");

            return ErroresConsulta.Ejecutar(() => new CatalogoCrud().Guardar(idCuenta, id, solicitud));
        }

        public CatalogoItem CambiarEstado(int idCuenta, int id, bool activo)
            => ErroresConsulta.Ejecutar(() => new CatalogoCrud().CambiarEstado(idCuenta, id, activo));
    }
}
