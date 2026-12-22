import { api, conParametros } from './cliente';

// ---------- CU-06: mermas por turno de reposición (Cajero y Administrador) ----------
const conAviso = (r) => {
  window.dispatchEvent(new Event('stock-cambiado')); // actualiza las alertas de stock (CU-12)
  return r;
};

export const registrarMermas = (datos) => api.post('/api/stock/mermas', datos).then(conAviso);

// ---------- CU-18: ajuste de inventario (solo Administrador) ----------
export const ajustarStock = (datos) => api.post('/api/stock/ajustes', datos).then(conAviso);

// ---------- CU-19: movimientos de stock (solo Administrador) ----------
export const listarMovimientos = ({ productoId, desde, hasta, tipo } = {}) =>
  api.get(conParametros('/api/stock/movimientos', { productoId, desde, hasta, tipo }));

// ---------- CU-12: alertas de stock mínimo (Cajero y Administrador) ----------
export const listarAlertas = () => api.get('/api/stock/alertas');
