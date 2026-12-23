'use strict';

// servicio compartido para subir fotos con el widget de Cloudinary (preset unsigned)
// cada foto subida se entrega con las 5 claves exactas que recibe SP_ENVIAR_DECLARACION_PROPIEDAD
const SubirImagenService = (function () {

    function aFotoApi(info) {
        const formato = String(info.format || '').toLowerCase();
        return {
            PublicIdCloudinary: info.public_id,
            UrlSegura: info.secure_url,
            NombreArchivo: info.original_filename + '.' + formato,
            Formato: formato,
            TamanoBytes: info.bytes
        };
    }

    // opciones: { maxArchivos, alSubir(foto), alError(mensaje) }
    function abrir(opciones) {
        const maxArchivos = Math.min(opciones.maxArchivos, CLOUDINARY_MAX_FOTOS);
        if (maxArchivos < 1) {
            opciones.alError('Ya adjuntaste el máximo de ' + CLOUDINARY_MAX_FOTOS + ' fotografías.');
            return;
        }
        if (typeof cloudinary === 'undefined') {
            opciones.alError('No se pudo cargar el servicio de imágenes. Revise su conexión e intente de nuevo.');
            return;
        }
        if (!CLOUDINARY_CLOUD_NAME || !CLOUDINARY_UPLOAD_PRESET) {
            opciones.alError('El servicio de imágenes no está configurado.');
            return;
        }

        const widget = cloudinary.createUploadWidget({
            cloudName: CLOUDINARY_CLOUD_NAME,
            uploadPreset: CLOUDINARY_UPLOAD_PRESET,
            multiple: true,
            maxFiles: maxArchivos,
            clientAllowedFormats: CLOUDINARY_FORMATOS,
            maxFileSize: CLOUDINARY_MAX_BYTES,
            sources: ['local', 'camera']
        }, (error, resultado) => {
            if (error) {
                opciones.alError('No se pudo subir la fotografía. Intente de nuevo.');
                return;
            }
            if (resultado && resultado.event === 'success') {
                opciones.alSubir(aFotoApi(resultado.info));
            }
        });
        widget.open();
    }

    return { abrir: abrir };
})();
