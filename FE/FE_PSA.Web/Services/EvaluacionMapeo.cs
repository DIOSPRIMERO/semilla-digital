using System.Globalization;
using FE_PSA.Web.Models.Visitas;

namespace FE_PSA.Web.Services
{
    // convierte entre los valores del API (códigos) y los del formulario de evaluación (textos)
    // mismos catálogos que el registro de fincas
    public static class EvaluacionMapeo
    {
        private const string Si = "Sí";
        private const string No = "No";
        private const string Otra = "Otra";

        private static readonly (string Codigo, string Texto)[] Pendientes =
        {
            ("Plana", "Plana"), ("Inclinada", "Inclinada"), ("MuyInclinada", "Muy inclinada")
        };

        private static readonly (string Codigo, string Texto)[] Vegetaciones =
        {
            ("BosquePrimario", "Bosque primario"), ("BosqueSecundario", "Bosque secundario"),
            ("Plantacion", "Plantación forestal"), ("Otra", Otra)
        };

        // respaldo por si no responde el catálogo
        private static readonly string[] UsosSuelo = { "Conservación", "Ganadería", "Agricultura", "Otro" };

        public static EvaluacionFincaViewModel CrearModelo(EvaluacionApi evaluacion, string paso,
            IReadOnlyList<string>? usosActivos, IReadOnlyList<EvidenciaApi>? evidencias)
        {
            var tecnica = evaluacion.VersionTecnica;

            // sin borrador, lo observado empieza igual a lo declarado y el ingeniero cambia solo lo distinto
            var hectareas = tecnica?.HectareasValidadas ?? evaluacion.Hectareas;
            var pendiente = tecnica?.PendienteValidada ?? evaluacion.PendienteDeclarada;
            var rios = tecnica?.TieneRiosQuebradasValidado ?? evaluacion.TieneRiosQuebradas;
            var cantidad = tecnica?.CantidadNacientesValidada ?? evaluacion.CantidadNacientes;
            var vegetacion = tecnica?.TipoVegetacionValidada ?? evaluacion.TipoVegetacion;
            var vegetacionOtra = tecnica is null ? evaluacion.VegetacionOtra : tecnica.VegetacionOtraValidada;
            var suelo = tecnica?.UsoSueloValidado ?? evaluacion.UsoSuelo;

            var usos = (usosActivos is { Count: > 0 } ? usosActivos : UsosSuelo).ToList();
            foreach (var uso in new[] { evaluacion.UsoSuelo, suelo })
                if (!string.IsNullOrWhiteSpace(uso) && !usos.Contains(uso))
                    usos.Add(uso);

            var campos = new List<CampoEvaluacionViewModel>
            {
                new("hectareas", "Hectáreas", "Hectáreas", Numero(evaluacion.Hectareas), Numero(hectareas), "numero", []),
                new("pendiente", "Pendiente", "Tipo de superficie", Texto(Pendientes, evaluacion.PendienteDeclarada), Texto(Pendientes, pendiente),
                    "seleccion", Pendientes.Select(p => p.Texto).ToList()),
                new("rios", "Ríos o quebradas", "Ríos o quebradas", SiNo(evaluacion.TieneRiosQuebradas), SiNo(rios), "seleccion", [Si, No]),
                new("nacientes", "Nacientes", "Nacientes", SiNo(evaluacion.CantidadNacientes > 0), SiNo(cantidad > 0), "seleccion", [Si, No]),
                new("cantidad", "Cantidad de nacientes", "Cantidad de nacientes",
                    evaluacion.CantidadNacientes.ToString(CultureInfo.InvariantCulture), cantidad.ToString(CultureInfo.InvariantCulture), "numero", []),
                new("vegetacion", "Tipo de vegetación", "Tipo de vegetación", Texto(Vegetaciones, evaluacion.TipoVegetacion), Texto(Vegetaciones, vegetacion),
                    "seleccion", Vegetaciones.Select(v => v.Texto).ToList()),
                new("vegetacionotra", "Descripción de la vegetación", "Descripción de la vegetación", evaluacion.VegetacionOtra, vegetacionOtra, "texto", []),
                new("suelo", "Uso de suelo", "Uso de suelo", evaluacion.UsoSuelo, suelo, "seleccion", usos)
            };

            var ultimoGuardado = tecnica is null ? null : UltimoGuardado(evaluacion.NombreIngeniero, tecnica.FechaEvaluacion);

            return new EvaluacionFincaViewModel(
                evaluacion.IdPropiedad.ToString(CultureInfo.InvariantCulture), TextosFinca.Nombre(evaluacion.Nombre, evaluacion.IdPropiedad), paso,
                campos, tecnica?.Observaciones ?? string.Empty, evidencias ?? [],
                evaluacion.Id, ultimoGuardado);
        }

        // devuelve el cuerpo para POST api/Evaluacion/{id} o un mensaje de error
        public static (object? Cuerpo, string? Error) CrearSolicitudApi(SolicitudGuardarEvaluacion solicitud)
        {
            if (!decimal.TryParse(solicitud.Hectareas, NumberStyles.Number, CultureInfo.InvariantCulture, out var hectareas) || hectareas <= 0)
                return (null, "Ingresa un área mayor que cero.");
            if (decimal.Round(hectareas, 4) != hectareas)
                return (null, "Las hectáreas admiten como máximo cuatro decimales.");

            var pendiente = Codigo(Pendientes, solicitud.Pendiente);
            if (pendiente is null)
                return (null, "Selecciona la pendiente observada.");

            if (solicitud.Rios is not (Si or No))
                return (null, "Indica si hay ríos o quebradas.");
            if (solicitud.Nacientes is not (Si or No))
                return (null, "Indica si hay nacientes.");

            var cantidad = 0;
            if (solicitud.Nacientes == Si &&
                (!int.TryParse(solicitud.Cantidad, NumberStyles.None, CultureInfo.InvariantCulture, out cantidad) || cantidad < 1 || cantidad > 999))
                return (null, "Ingresa la cantidad de nacientes, de 1 a 999.");

            var vegetacion = Codigo(Vegetaciones, solicitud.Vegetacion);
            if (vegetacion is null)
                return (null, "Selecciona el tipo de vegetación observado.");
            var vegetacionOtra = vegetacion == Otra ? solicitud.VegetacionOtra?.Trim() : null;
            if (vegetacion == Otra && string.IsNullOrEmpty(vegetacionOtra))
                return (null, "Describe la vegetación observada.");

            if (string.IsNullOrWhiteSpace(solicitud.Suelo))
                return (null, "Selecciona el uso de suelo observado.");

            return (new
            {
                hectareasValidadas = hectareas,
                pendienteValidada = pendiente,
                tieneRiosQuebradasValidado = solicitud.Rios == Si,
                cantidadNacientesValidada = cantidad,
                tipoVegetacionValidada = vegetacion,
                vegetacionOtraValidada = vegetacionOtra,
                usoSueloValidado = solicitud.Suelo.Trim(),
                observaciones = string.IsNullOrWhiteSpace(solicitud.Observaciones) ? null : solicitud.Observaciones.Trim()
            }, null);
        }

        public static string UltimoGuardado(string nombreIngeniero, DateTime fechaUtc)
            => $"Guardado por {nombreIngeniero} el {FechaCostaRica.Fecha(fechaUtc)} a las {FechaCostaRica.Hora(fechaUtc)}.";

        private static string Numero(decimal valor) => valor.ToString("0.####", CultureInfo.InvariantCulture);

        private static string SiNo(bool valor) => valor ? Si : No;

        private static string Texto((string Codigo, string Texto)[] catalogo, string codigo)
            => catalogo.FirstOrDefault(c => c.Codigo == codigo).Texto ?? codigo;

        private static string? Codigo((string Codigo, string Texto)[] catalogo, string? texto)
            => catalogo.FirstOrDefault(c => c.Texto == texto).Codigo;
    }
}
