// Guarda el token de sesión en sessionStorage: dura mientras la pestaña esté abierta.
// Al cerrar el navegador de la caja, la sesión se pierde y hay que volver a ingresar (más seguro en una PC compartida).

const CLAVE = 'ranchova.sesion';

export const EVENTO_SESION_VENCIDA = 'ranchova:sesion-vencida';

export function leerSesion() {
  try {
    const sesion = JSON.parse(sessionStorage.getItem(CLAVE));
    if (!sesion?.token || !sesion?.expiraEn) return null;
    if (new Date(sesion.expiraEn) <= new Date()) {
      borrarSesion();
      return null;
    }
    return sesion;
  } catch {
    return null;
  }
}

export function guardarSesion(token, expiraEn) {
  sessionStorage.setItem(CLAVE, JSON.stringify({ token, expiraEn }));
}

export function borrarSesion() {
  sessionStorage.removeItem(CLAVE);
}

// La API respondió 401 a una llamada con sesión: el token venció o el usuario fue desactivado (CP-17, CP-18).
export function avisarSesionVencida() {
  window.dispatchEvent(new Event(EVENTO_SESION_VENCIDA));
}
