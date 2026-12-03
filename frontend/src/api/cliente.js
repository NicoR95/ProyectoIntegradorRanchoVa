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

async function solicitud(metodo, ruta, cuerpo) {
  // Cada llamada envía el token de sesión que entregó la API al iniciar sesión (CU-01).
  const token = leerSesion()?.token;

  let respuesta;
  try {
    respuesta = await fetch(config.apiUrl + ruta, {
      method: metodo,
      headers: {
        'Content-Type': 'application/json',
        ...(token ? { Authorization: `Bearer ${token}` } : {}),
      },
      body: cuerpo === undefined ? undefined : JSON.stringify(cuerpo),
    });
  } catch {
    throw new ErrorApi(0, 'No se pudo conectar con el servidor. Revisá que la API esté en ejecución.');
  }

  const texto = await respuesta.text();
  let datos = null;
  try {
    datos = texto ? JSON.parse(texto) : null;
  } catch {
    datos = null;
  }

  if (!respuesta.ok) {
    // Fuera del inicio de sesión, un 401 significa que la sesión venció o el usuario fue desactivado.
    if (respuesta.status === 401 && !ruta.startsWith('/api/auth/')) avisarSesionVencida();

    const mensaje =
      datos?.detail ??
      primerErrorDeValidacion(datos) ??
      mensajesPorEstado[respuesta.status] ??
      `Error ${respuesta.status} al comunicarse con el servidor.`;
    throw new ErrorApi(respuesta.status, mensaje);
  }
  return datos;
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
};
