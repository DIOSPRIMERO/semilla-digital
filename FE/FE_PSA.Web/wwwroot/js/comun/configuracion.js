// url del API: sale de Api:BaseUrl en appsettings, la misma que usa el login
const API_URL_BASE = (window.API_URL_BASE || 'https://localhost:7266').replace(/\/+$/, '');

// cloudinary: salen de Cloudinary en la configuración del sitio (nunca poner el API Secret aquí)
const CLOUDINARY_CLOUD_NAME = (window.CLOUDINARY_CUENTA || {}).nube || '';
const CLOUDINARY_UPLOAD_PRESET = (window.CLOUDINARY_CUENTA || {}).preset || '';
const CLOUDINARY_MAX_FOTOS = 10;
const CLOUDINARY_MAX_BYTES = 5242880;
const CLOUDINARY_FORMATOS = ['jpg', 'jpeg', 'png'];
