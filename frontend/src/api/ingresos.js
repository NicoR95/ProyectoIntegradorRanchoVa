import { api, conParametros } from './cliente';

// ---------- CU-05: ingresos de mercadería (solo Administrador) ----------
export const listarIngresos = ({ proveedorId, desde, hasta } = {}) =>
  api.get(conParametros('/api/ingresos', { proveedorId, desde, hasta }));

export const obtenerIngreso = (id) => api.get(`/api/ingresos/${id}`);

const conAviso = (r) => {
  window.dispatchEvent(new Event('stock-cambiado')); // actualiza las alertas de stock (CU-12)
  return r;
};

export const registrarIngreso = (datos) => api.post('/api/ingresos', datos).then(conAviso);

// ---------- RN-21: el Administrador completa lo que registró el Cajero ----------
export const completarCostosIngreso = (id, datos) => api.post(`/api/ingresos/${id}/costos`, datos);

export const asociarFacturaIngreso = (id, facturaId) => api.post(`/api/ingresos/${id}/factura/${facturaId}`);

export const marcarIngresoSinFactura = (id) => api.post(`/api/ingresos/${id}/sin-factura`);
