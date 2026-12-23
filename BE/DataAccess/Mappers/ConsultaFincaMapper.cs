using System.Text.Json;
using DataAccess.Dao;
using DTO;

namespace DataAccess.Mappers
{
    // lista y detalle de fincas (SP_consulta_fincas.sql) y planes de pago (SP_consulta_planes.sql)
    public class ConsultaFincaMapper
    {
        #region Operaciones

        public SqlOperation GetListaStatement(int idCuenta) => ConCuenta("SP_LISTAR_PROPIEDADES", idCuenta);

        public SqlOperation GetPlanesStatement(int idCuenta) => ConCuenta("SP_LISTAR_PLANES_PAGO", idCuenta);

        public SqlOperation GetDetalleStatement(int idCuenta, int idPropiedad)
        {
            var operation = ConCuenta("SP_OBTENER_DETALLE_PROPIEDAD", idCuenta);
            operation.AddIntParam("IdPropiedad", idPropiedad);
            return operation;
        }

        private static SqlOperation ConCuenta(string procedimiento, int idCuenta)
        {
            var operation = new SqlOperation { ProcedureName = procedimiento };
            operation.AddIntParam("IdCuentaAcceso", idCuenta);
            return operation;
        }

        #endregion

        #region Lecturas

        public FincaResumen BuildResumen(Dictionary<string, object> row)
        {
            var finca = new FincaResumen();
            LlenarResumen(finca, row);
            return finca;
        }

        public FincaDetalle BuildDetalle(Dictionary<string, object> row)
        {
            var finca = new FincaDetalle
            {
                NumeroEnvio = row.Entero("NumeroEnvio"),
                FechaEnvio = row.FechaUtc("FechaEnvio"),
                Latitud = row.Decimal("Latitud"),
                Longitud = row.Decimal("Longitud"),
                Direccion = row.Texto("Direccion"),
                PendienteDeclarada = row.Texto("PendienteDeclarada"),
                TieneRiosQuebradas = row.Bit("TieneRiosQuebradas"),
                CantidadNacientes = row.Entero("CantidadNacientes"),
                TipoVegetacion = row.Texto("TipoVegetacion"),
                VegetacionOtra = row.TextoONulo("VegetacionOtra"),
                UsoSuelo = row.Texto("UsoSuelo"),
                ComentarioDueno = row.TextoONulo("ComentarioDueno"),
                Fotos = LeerFotos(row, "FotosJson"),
                EstadoVisita = row.TextoONulo("EstadoVisita"),
                Ingeniero = row.TextoONulo("Ingeniero")
            };
            LlenarResumen(finca, row);

            if (!row.EsNulo("IdVersionTecnica"))
            {
                finca.Decision = BuildDecision(row);
                if (finca.Decision.Resultado == ResultadoEvaluacion.Aprobada)
                    finca.Plan = BuildPlan(row);
            }
            return finca;
        }

        public PlanPagoResumen BuildPlanResumen(Dictionary<string, object> row) => new()
        {
            Id = row.Entero("IdPropiedad"),
            Nombre = row.TextoONulo("Nombre"),
            Propietario = row.Texto("Propietario"),
            IdVersionTecnica = row.Entero("IdVersionTecnica"),
            IdPlan = row.EnteroONulo("IdPlan"),
            EstadoPlan = row.Texto("EstadoPlan"),
            PagoMensual = row.DecimalONulo("PagoMensual"),
            ProximoPago = row.DiaONulo("ProximoPago"),
            UltimoPago = row.DiaONulo("UltimoPago"),
            PagoPendienteMes = row.Bit("PagoPendienteMes")
        };

        private static void LlenarResumen(FincaResumen finca, Dictionary<string, object> row)
        {
            finca.Id = row.Entero("IdPropiedad");
            finca.Nombre = row.TextoONulo("Nombre");
            finca.Estado = row.Texto("Estado");
            finca.FechaRegistro = row.FechaUtc("FechaRegistro");
            finca.Propietario = row.Texto("Propietario");
            finca.Provincia = row.Texto("Provincia");
            finca.Canton = row.Texto("Canton");
            finca.Distrito = row.Texto("Distrito");
            finca.Hectareas = row.Decimal("Hectareas");
        }

        private static DecisionFinca BuildDecision(Dictionary<string, object> row) => new()
        {
            IdVersionTecnica = row.Entero("IdVersionTecnica"),
            Resultado = row.Texto("Resultado"),
            MotivoRechazo = row.TextoONulo("MotivoRechazo"),
            Observaciones = row.TextoONulo("Observaciones"),
            FechaEvaluacion = row.FechaUtc("FechaEvaluacion"),
            TieneDiscrepancias = row.Bit("TieneDiscrepancias"),
            HectareasValidadas = row.DecimalONulo("HectareasValidadas"),
            PendienteValidada = row.Texto("PendienteValidada"),
            TieneRiosQuebradasValidado = row.Bit("TieneRiosQuebradasValidado"),
            CantidadNacientesValidada = row.Entero("CantidadNacientesValidada"),
            TipoVegetacionValidada = row.Texto("TipoVegetacionValidada"),
            VegetacionOtraValidada = row.TextoONulo("VegetacionOtraValidada"),
            UsoSueloValidado = row.Texto("UsoSueloValidado"),
            Evidencias = LeerFotos(row, "EvidenciasJson")
        };

        private static PlanFinca BuildPlan(Dictionary<string, object> row) => new()
        {
            IdPlan = row.EnteroONulo("IdPlan"),
            IdVersionTecnica = row.Entero("IdVersionTecnica"),
            Estado = row.TextoONulo("EstadoPlan") ?? "Pendiente",
            PagoMensual = row.DecimalONulo("PagoMensual"),
            FechaActivacion = row.DiaONulo("FechaActivacion"),
            ProximoPago = row.DiaONulo("ProximoPago")
        };

        // FOR JSON devuelve NULL cuando no hay fotos
        private static List<FotoFinca> LeerFotos(Dictionary<string, object> row, string columna)
        {
            var json = row.TextoONulo(columna);
            return string.IsNullOrEmpty(json) ? [] : JsonSerializer.Deserialize<List<FotoFinca>>(json) ?? [];
        }

        #endregion
    }
}
