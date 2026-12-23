using DataAccess.Dao;
using DataAccess.Mappers;
using DTO;

namespace DataAccess.Crud
{
    public class CuentaAccesoCrud : CrudFactory
    {
        private readonly CuentaAccesoMapper _mapper;

        public CuentaAccesoCrud()
        {
            _mapper = new CuentaAccesoMapper();
            _sqldao = SqlDao.GetInstance();
        }

        public override void Create(BaseClass dto)
        {
            CrearPropietario((CuentaAcceso)dto);
        }

        // el SP devuelve una fila, por eso va con query
        public int CrearPropietario(CuentaAcceso cuenta)
        {
            var operation = _mapper.GetCreateStatement(cuenta);
            var results = _sqldao.ExecuteStoredProcedureWithQuery(operation);
            return int.Parse(results[0]["Id"].ToString()!);
        }

        public int CrearIngenieroForestal(CuentaAcceso cuenta)
        {
            var operation = _mapper.GetCrearIngenieroForestalStatement(cuenta);
            var results = _sqldao.ExecuteStoredProcedureWithQuery(operation);
            return int.Parse(results[0]["Id"].ToString()!);
        }

        // null si no existe
        public CuentaAcceso? ObtenerPorCorreo(string correo)
        {
            var operation = _mapper.GetObtenerPorCorreoStatement(correo);
            var results = _sqldao.ExecuteStoredProcedureWithQuery(operation);

            if (results.Count > 0)
            {
                return (CuentaAcceso)_mapper.BuildObject(results[0]);
            }
            return null;
        }

        public override void Update(BaseClass dto) { throw new NotImplementedException(); }
        public override void Delete(BaseClass dto) { throw new NotImplementedException(); }
        public override List<T> RetrieveAll<T>() { throw new NotImplementedException(); }
        public override T RetrieveById<T>(int pId) { throw new NotImplementedException(); }
    }
}
