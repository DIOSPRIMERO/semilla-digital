using DataAccess.Dao;
using DataAccess.Mappers;
using DTO;

namespace DataAccess.Crud
{
    public class TokenOtpCrud : CrudFactory
    {
        private readonly TokenOtpMapper _mapper;

        public TokenOtpCrud()
        {
            _mapper = new TokenOtpMapper();
            _sqldao = SqlDao.GetInstance();
        }

        // la base pone las fechas e invalida los códigos anteriores
        public TokenOtp Crear(int idCuentaAcceso, string codigoHash, string proposito, int vigenciaSegundos)
        {
            var operation = _mapper.GetCrearStatement(idCuentaAcceso, codigoHash, proposito, vigenciaSegundos);
            var results = _sqldao.ExecuteStoredProcedureWithQuery(operation);
            return (TokenOtp)_mapper.BuildObject(results[0]);
        }

        // null si ya se usó o venció
        public TokenOtp? ObtenerDisponible(int idToken, int idCuentaAcceso, string proposito)
        {
            var operation = _mapper.GetObtenerStatement(idToken, idCuentaAcceso, proposito);
            var results = _sqldao.ExecuteStoredProcedureWithQuery(operation);

            if (results.Count > 0)
            {
                return (TokenOtp)_mapper.BuildObject(results[0]);
            }
            return null;
        }

        // consume el token y activa la cuenta o cambia la contraseña
        public void Confirmar(int idToken, int idCuentaAcceso, string proposito, string codigoHashVerificado, string? claveHashNueva)
        {
            var operation = _mapper.GetConfirmarStatement(idToken, idCuentaAcceso, proposito, codigoHashVerificado, claveHashNueva);
            _sqldao.ExecuteStoredProcedureWithQuery(operation);
        }

        public override void Create(BaseClass dto) { throw new NotImplementedException(); }
        public override void Update(BaseClass dto) { throw new NotImplementedException(); }
        public override void Delete(BaseClass dto) { throw new NotImplementedException(); }
        public override List<T> RetrieveAll<T>() { throw new NotImplementedException(); }
        public override T RetrieveById<T>(int pId) { throw new NotImplementedException(); }
    }
}
