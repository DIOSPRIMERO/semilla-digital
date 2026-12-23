using DataAccess.Dao;
using DTO;

namespace DataAccess.Mappers
{
    // catálogos (Database/StoredProcedures/SP_catalogos.sql)
    public class CatalogoMapper
    {
        public SqlOperation GetListaStatement(bool soloActivos)
        {
            var operation = new SqlOperation { ProcedureName = "SP_LISTAR_CATALOGO_ITEMS" };
            operation.AddBitParam("SoloActivos", soloActivos);
            return operation;
        }

        // sin id agrega, con id edita
        public SqlOperation GetGuardarStatement(int idCuenta, int? id, SolicitudCatalogoItem solicitud)
        {
            var operation = new SqlOperation { ProcedureName = "SP_GUARDAR_CATALOGO_ITEM" };
            operation.AddIntParam("IdCuentaAcceso", idCuenta);
            if (id.HasValue) operation.AddIntParam("Id", id.Value);
            operation.AddVarcharParam("Catalogo", solicitud.Catalogo);
            operation.AddVarcharParam("Codigo", solicitud.Codigo);
            operation.AddVarcharParam("Descripcion", solicitud.Descripcion);
            return operation;
        }

        public SqlOperation GetEstadoStatement(int idCuenta, int id, bool activo)
        {
            var operation = new SqlOperation { ProcedureName = "SP_CAMBIAR_ESTADO_CATALOGO_ITEM" };
            operation.AddIntParam("IdCuentaAcceso", idCuenta);
            operation.AddIntParam("Id", id);
            operation.AddBitParam("Activo", activo);
            return operation;
        }

        public CatalogoItem BuildItem(Dictionary<string, object> row) => new()
        {
            Id = row.Entero("Id"),
            Catalogo = row.Texto("Catalogo"),
            Codigo = row.Texto("Codigo"),
            Descripcion = row.Texto("Descripcion"),
            EsSistema = row.Bit("EsSistema"),
            Activo = row.Bit("Activo")
        };
    }
}
