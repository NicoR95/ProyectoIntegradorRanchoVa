import { api, conParametros } from './cliente';

// ---------- CU-04: proveedores (solo Administrador) ----------
export const listarProveedores = ({ texto, incluirInactivos } = {}) =>
  api.get(conParametros('/api/proveedores', { texto, incluirInactivos }));

export const crearProveedor = (datos) => api.post('/api/proveedores', datos);

export const actualizarProveedor = (id, datos) => api.put(`/api/proveedores/${id}`, datos);

export const desactivarProveedor = (id) => api.post(`/api/proveedores/${id}/desactivar`);

export const activarProveedor = (id) => api.post(`/api/proveedores/${id}/activar`);
