using DataAccess.Crud;
using DTO;

namespace AppLogic
{
    public interface IConsultaFincaManager
    {
        List<FincaResumen> Listar(int idCuenta);
        FincaDetalle ObtenerDetalle(int idCuenta, int idPropiedad);
        List<PlanPagoResumen> ListarPlanes(int idCuenta);
    }

    // consultas de fincas y planes para el administrador y el ingeniero
    public class ConsultaFincaManager : IConsultaFincaManager
    {
        public List<FincaResumen> Listar(int idCuenta)
            => ErroresConsulta.Ejecutar(() => new ConsultaFincaCrud().Listar(idCuenta));

        public FincaDetalle ObtenerDetalle(int idCuenta, int idPropiedad)
        {
            if (idPropiedad <= 0)
                throw new ArgumentException("Indique una finca válida.");
            return ErroresConsulta.Ejecutar(() => new ConsultaFincaCrud().ObtenerDetalle(idCuenta, idPropiedad));
        }

        public List<PlanPagoResumen> ListarPlanes(int idCuenta)
            => ErroresConsulta.Ejecutar(() => new ConsultaFincaCrud().ListarPlanes(idCuenta));
    }
}
