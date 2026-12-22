import { config } from '../config';
import { avisarSesionVencida, leerSesion } from '../auth/sesionGuardada';

export class ErrorApi extends Error {
  constructor(estado, mensaje) {
    super(mensaje);
    this.estado = estado;
  }
}

const mensajesPorEstado = {
  401: 'Tu sesión venció o no es válida. Volvé a iniciar sesión.',
  403: 'No tenés permiso para hacer esta operación.',
  404: 'No se encontró lo que buscabas.',
  409: 'La operación entra en conflicto con datos existentes.',
  429: 'Demasiados intentos. Esperá un minuto y volvé a probar.',
};

// Toma el primer error de validación que devuelve ASP.NET Core (ValidationProblemDetails).
function primerErrorDeValidacion(datos) {
  const errores = datos?.errors;
  if (!errores) return null;
  const primero = Object.values(errores).flat()[0];
  return primero ? `Revisá los datos ingresados: ${primero}` : null;
}

async function enviar(metodo, ruta, cuerpo) {
  // Cada llamada envía el token de sesión que entregó la API al iniciar sesión (CU-01).
  const token = leerSesion()?.token;
  // Un formulario con archivos (FormData) lo arma el navegador con su propio Content-Type.
  const esFormulario = cuerpo instanceof FormData;

  try {
    return await fetch(config.apiUrl + ruta, {
      method: metodo,
      headers: {
        ...(esFormulario || cuerpo === undefined ? {} : { 'Content-Type': 'application/json' }),
        ...(token ? { Authorization: `Bearer ${token}` } : {}),
      },
      body: cuerpo === undefined ? undefined : esFormulario ? cuerpo : JSON.stringify(cuerpo),
    });
  } catch {
    throw new ErrorApi(0, 'No se pudo conectar con el servidor. Revisá que la API esté en ejecución.');
  }
}

async function solicitud(metodo, ruta, cuerpo) {
  const respuesta = await enviar(metodo, ruta, cuerpo);

  const texto = await respuesta.text();
  let datos = null;
  try {
    datos = texto ? JSON.parse(texto) : null;
  } catch {
    datos = null;
  }

  if (!respuesta.ok) throw errorDeRespuesta(respuesta, ruta, datos);
  return datos;
}

function errorDeRespuesta(respuesta, ruta, datos) {
  // Fuera del inicio de sesión, un 401 significa que la sesión venció o el usuario fue desactivado.
  if (respuesta.status === 401 && !ruta.startsWith('/api/auth/')) avisarSesionVencida();

  const mensaje =
    datos?.detail ??
    primerErrorDeValidacion(datos) ??
    mensajesPorEstado[respuesta.status] ??
    `Error ${respuesta.status} al comunicarse con el servidor.`;
  return new ErrorApi(respuesta.status, mensaje);
}

// Descarga un archivo protegido (por ejemplo, la foto de una factura) y devuelve una URL local para verlo.
// No alcanza con un enlace común, porque la API exige el token de sesión en el encabezado.
async function archivo(ruta) {
  const respuesta = await enviar('GET', ruta);
  if (!respuesta.ok) {
    let datos = null;
    try {
      datos = await respuesta.json();
    } catch {
      datos = null;
    }
    throw errorDeRespuesta(respuesta, ruta, datos);
  }
  return URL.createObjectURL(await respuesta.blob());
}

export function conParametros(ruta, parametros) {
  const q = new URLSearchParams();
  Object.entries(parametros).forEach(([clave, valor]) => {
    if (valor !== undefined && valor !== null && valor !== '') q.append(clave, String(valor));
  });
  const cadena = q.toString();
  return cadena ? `${ruta}?${cadena}` : ruta;
}

export const api = {
  get: (ruta) => solicitud('GET', ruta),
  post: (ruta, cuerpo) => solicitud('POST', ruta, cuerpo),
  put: (ruta, cuerpo) => solicitud('PUT', ruta, cuerpo),
  delete: (ruta) => solicitud('DELETE', ruta),
  archivo,
};
