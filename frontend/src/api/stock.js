import { api, conParametros } from './cliente';

// ---------- CU-06: mermas por turno de reposición (Cajero y Administrador) ----------
export const registrarMermas = (datos) => api.post('/api/stock/mermas', datos);

// ---------- CU-18: ajuste de inventario (solo Administrador) ----------
export const ajustarStock = (datos) => api.post('/api/stock/ajustes', datos);

// ---------- CU-19: movimientos de stock (solo Administrador) ----------
export const listarMovimientos = ({ productoId, desde, hasta, tipo } = {}) =>
  api.get(conParametros('/api/stock/movimientos', { productoId, desde, hasta, tipo }));
