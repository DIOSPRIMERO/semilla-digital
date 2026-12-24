# Fotografías: datos y componente de carga

Documento del formato de las fotografías de la finca y del componente compartido que las sube.
Aplica al registro, a la corrección (reenvío) y a la evaluación del ingeniero.

## 1. Cómo se suben

Las fotos se suben desde el navegador con el widget de Cloudinary (preset sin firma, "unsigned"),
con `wwwroot/js/comun/subirimagenservice.js`. El servidor del sistema no recibe archivos: recibe los datos que Cloudinary devuelve al terminar la subida.

## 2. Contrato de datos

Cada foto es un objeto con **exactamente estas 5 claves**. Si falta una o sobra otra,
`SP_ENVIAR_DECLARACION_PROPIEDAD` rechaza el envío. Se envían como un arreglo de hasta 10 objetos
en el parámetro `@FotosJson`. La tabla `Evidencia` usa los mismos campos.

| Clave | Origen en la respuesta de Cloudinary | Ejemplo |
|---|---|---|
| `PublicIdCloudinary` | `result.info.public_id` | `psa/fincas/abc123` |
| `UrlSegura` | `result.info.secure_url` | `https://res.cloudinary.com/.../abc123.jpg` |
| `NombreArchivo` | `result.info.original_filename` + `"."` + `result.info.format` | `finca-norte.jpg` |
| `Formato` | `result.info.format`, en minúsculas | `jpg` |
| `TamanoBytes` | `result.info.bytes` | `2048576` |

Ejemplo de `@FotosJson`:

```json
[
  {
    "PublicIdCloudinary": "psa/fincas/abc123",
    "UrlSegura": "https://res.cloudinary.com/.../abc123.jpg",
    "NombreArchivo": "finca-norte.jpg",
    "Formato": "jpg",
    "TamanoBytes": 2048576
  }
]
```

## 3. Reglas

- Formatos permitidos: JPG, JPEG y PNG.
- Tamaño máximo: 5 MB por foto (5242880 bytes).
- Máximo 10 fotos por declaración.
- El texto alternativo ya no se pide al usuario: el widget no lo ofrece y la tabla no tiene columna
  para guardarlo. Se genera al mostrar la foto: "Fotografía 2 de la finca Las Palmas".

## 4. Configuración

Cada quien usa su propia cuenta de Cloudinary (el plan gratuito alcanza y no pide tarjeta).

1. En Cloudinary, abrir Settings > Upload > Upload Presets > Add Upload Preset y crear un preset con:

   | Ajuste | Valor |
   |---|---|
   | Signing mode | Unsigned |
   | Asset folder | `psa/fincas` |
   | Disallow public ID | activado |
   | Prepend a path to the public ID | Use the initial asset folder path |
   | Allowed formats (Optimize and Deliver) | `jpg,jpeg,png` |

2. Guardar el nombre de la nube y el del preset fuera del repositorio:

   ```bash
   dotnet user-secrets --project FE/FE_PSA.Web set "Cloudinary:CloudName" "SU_NUBE"
   dotnet user-secrets --project FE/FE_PSA.Web set "Cloudinary:UploadPreset" "SU_PRESET"
   ```

3. Reiniciar el sitio. Las fotos que se suban quedan en Cloudinary, en Assets > Folders > `psa` > `fincas`.

Sin esta configuración el sistema funciona y muestra las fotos ya guardadas, pero no permite subir nuevas.
Los límites están en `wwwroot/js/comun/configuracion.js`: `CLOUDINARY_MAX_FOTOS`, `CLOUDINARY_MAX_BYTES` y `CLOUDINARY_FORMATOS`.

Seguridad:

- El API Secret de Cloudinary nunca va en el frontend ni en el repositorio.
- La nube y el preset llegan al navegador porque el widget los necesita, y con ellos cualquiera puede subir archivos a la cuenta.
  Por eso no se publican en el repositorio, y el preset limita los formatos y la carpeta.
- El límite de 5 MB lo aplica el widget en el navegador. Cloudinary no ofrece ese ajuste en la
  pantalla del preset, así que no se refuerza desde el servidor de Cloudinary.

## 5. Componente `_CargaFotos`

Archivos:

- `Views/Shared/_CargaFotos.cshtml`: botón del widget y lista de fotos.
- `wwwroot/js/comun/cargafotos.js`: clase `CargaFotos`, maneja la lista.
- `wwwroot/js/comun/subirimagenservice.js`: servicio que abre el widget y entrega cada foto con las 5 claves.
- `wwwroot/css/carga-fotos.css`: estilos de la lista (el registro ya los trae en `dueno.css`).

Uso en una pantalla:

```html
<partial name="_CargaFotos" />

@section Scripts {
    <script src="https://widget.cloudinary.com/v2.0/global/all.js" type="text/javascript"></script>
    <script src="~/js/comun/configuracion.js"></script>
    <script src="~/js/comun/subirimagenservice.js"></script>
    <script src="~/js/comun/cargafotos.js"></script>
}
```

```js
const cargaFotos = new CargaFotos('#cargaFotos', {
    nombreFinca: () => $('#txtNombre').val(),   // para el texto alternativo
    alCambiar: (fotos) => { /* se llama cada vez que cambia la lista */ }
});

cargaFotos.obtenerFotos();       // arreglo con las 5 claves, listo para @FotosJson
cargaFotos.establecerFotos(lista); // carga fotos ya guardadas (con las 5 claves)
cargaFotos.vaciar();
```

Opcional en el parcial: `ViewData["IdCargaFotos"]` y `ViewData["EtiquetaCargaFotos"]`.

## 6. Recorridos

| Recorrido | Pantalla |
|---|---|
| Registro | `Fincas/Registrar` (paso 3) |
| Corrección (reenvío) | `Fincas/Registrar?reenvio=...`, es la misma pantalla |
| Evaluación del ingeniero | `Visitas/Evaluacion`, sección "Fotografías de evidencia" |

## 7. Patrón de errores

Todos los errores del servicio llegan al componente por `alError(mensaje)` y se muestran en un aviso
dentro del componente (`role="alert"`). No se usan ventanas emergentes del navegador.

| Situación | Mensaje |
|---|---|
| Ya hay 10 fotos | "Ya adjuntaste el máximo de 10 fotografías." |
| No cargó el script de Cloudinary | "No se pudo cargar el servicio de imágenes. Revise su conexión e intente de nuevo." |
| Falta el nombre de la nube o el preset | "El servicio de imágenes no está configurado." |
| Falla la subida | "No se pudo subir la fotografía. Intente de nuevo." |
| Formato o tamaño no permitido | Lo rechaza el widget con su propio mensaje. |

Quitar una foto de la lista no la borra de Cloudinary: con un preset sin firma el navegador no puede borrar.

## 8. Fotos de ejemplo

`BE/Database/Base/03_datos_demo.sql` pone fotos de ejemplo en las fincas de demostración. Son tres imágenes que ya están
en Cloudinary, así que se ven sin configurar nada.
