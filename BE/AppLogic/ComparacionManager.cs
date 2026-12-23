using DataAccess.Crud;
using DTO;
using Microsoft.Data.SqlClient;

namespace AppLogic
{
    // tasks 85 y 89: arma la comparación entre la declaración y la versión técnica
    public class ComparacionManager
    {
        public ComparacionEvaluacion ObtenerComparacion(int idAsignacion, int idCuenta, int idRol)
        {
            if (idAsignacion <= 0)
                throw new Exception("Indique la visita que quiere comparar.");
            if (idCuenta <= 0)
                throw new Exception("Se requiere la cuenta que consulta.");

            VersionesEvaluacion versiones;
            try
            {
                versiones = new ComparacionCrud().ObtenerVersiones(idAsignacion, idCuenta, idRol);
            }
            catch (SqlException ex)
            {
                // los errores 51821 y 51822 ya traen un mensaje claro desde el SP
                if (ex.Number >= 51821 && ex.Number <= 51822)
                    throw new Exception(ex.Message);
                throw new Exception("No se pudo consultar la comparación, intente de nuevo.");
            }

            return ArmarComparacion(versiones, idRol);
        }

        private static ComparacionEvaluacion ArmarComparacion(VersionesEvaluacion v, int idRol)
        {
            var comparacion = new ComparacionEvaluacion();
            comparacion.Id = v.IdAsignacion;
            comparacion.IdAsignacion = v.IdAsignacion;
            comparacion.IdPropiedad = v.IdPropiedad;
            comparacion.IdDeclaracion = v.IdDeclaracion;
            comparacion.NumeroEnvio = v.NumeroEnvio;
            comparacion.DeclaradoPor = v.NombreDueno;
            comparacion.FechaDeclaracion = v.FechaEnvio;
            // el dueño ve la evaluación solo cuando ya tiene decisión, antes el ingeniero puede seguir editando
            bool esDueno = idRol == (int)RolEnum.Dueno;
            comparacion.TieneEvaluacion = v.IdVersionTecnica != null && (!esDueno || v.Resultado != null);
            comparacion.Resultado = v.Resultado;
            comparacion.TieneDiscrepancias = comparacion.TieneEvaluacion && v.TieneDiscrepancias == true;

            // el ingeniero solo aparece como autor cuando ya guardó la evaluación
            string? evaluadoPor = null;
            if (comparacion.TieneEvaluacion)
            {
                evaluadoPor = v.NombreIngeniero;
                comparacion.EvaluadoPor = v.NombreIngeniero;
                comparacion.FechaEvaluacion = v.FechaEvaluacion;
            }

            // con TieneDiscrepancias en 0 solo se muestra lo declarado, igual que guarda la base (#86)
            bool mostrarTecnico = comparacion.TieneDiscrepancias;
            if (comparacion.TieneEvaluacion && !mostrarTecnico)
                comparacion.Mensaje = "Sin diferencias con lo declarado";

            AgregarCampo(comparacion, "hectareas", "Hectáreas", Hectareas(v.Hectareas),
                mostrarTecnico && v.HectareasValidadas != null ? Hectareas(v.HectareasValidadas.Value) : null, evaluadoPor);
            AgregarCampo(comparacion, "pendiente", "Pendiente", v.PendienteDeclarada, mostrarTecnico ? v.PendienteValidada : null, evaluadoPor);
            AgregarCampo(comparacion, "rios", "Ríos o quebradas", SiNo(v.TieneRiosQuebradas), mostrarTecnico ? SiNoOpcional(v.TieneRiosQuebradasValidado) : null, evaluadoPor);
            AgregarCampo(comparacion, "nacientes", "Cantidad de nacientes", v.CantidadNacientes.ToString(), mostrarTecnico ? v.CantidadNacientesValidada?.ToString() : null, evaluadoPor);
            AgregarCampo(comparacion, "vegetacion", "Tipo de vegetación", v.TipoVegetacion, mostrarTecnico ? v.TipoVegetacionValidada : null, evaluadoPor);
            if (v.VegetacionOtra != null || (mostrarTecnico && v.VegetacionOtraValidada != null))
                AgregarCampo(comparacion, "vegetacionOtra", "Descripción de la vegetación", v.VegetacionOtra ?? string.Empty, mostrarTecnico ? v.VegetacionOtraValidada : null, evaluadoPor);
            AgregarCampo(comparacion, "usoSuelo", "Uso de suelo", v.UsoSuelo, mostrarTecnico ? v.UsoSueloValidado : null, evaluadoPor);

            return comparacion;
        }

        // task 85: un campo es diferente cuando ya hay valor evaluado y no coincide con el declarado
        private static void AgregarCampo(ComparacionEvaluacion comparacion, string campo, string etiqueta,
            string declarado, string? evaluado, string? evaluadoPor)
        {
            var item = new CampoComparado();
            item.Campo = campo;
            item.Etiqueta = etiqueta;
            item.Declarado = declarado;
            item.Evaluado = evaluado;
            item.DeclaradoPor = comparacion.DeclaradoPor;
            item.EvaluadoPor = evaluado == null ? null : evaluadoPor;
            item.EsDiferente = evaluado != null && evaluado.Trim() != declarado.Trim();

            if (item.EsDiferente)
                comparacion.CantidadDiferencias++;

            comparacion.Campos.Add(item);
        }

        private static string Hectareas(decimal valor)
        {
            return valor.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture);
        }

        private static string SiNo(bool valor)
        {
            return valor ? "Sí" : "No";
        }

        private static string? SiNoOpcional(bool? valor)
        {
            if (valor == null)
                return null;
            return SiNo(valor.Value);
        }
    }
}
