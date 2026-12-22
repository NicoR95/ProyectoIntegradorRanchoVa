import { api, conParametros } from './cliente';

// ---------- CU-24: empaques y rangos de peso (solo Administrador) ----------
export const listarEmpaques = ({ incluirInactivos } = {}) => api.get(conParametros('/api/empaques', { incluirInactivos }));

export const crearEmpaque = (datos) => api.post('/api/empaques', datos);

export const actualizarEmpaque = (id, datos) => api.put(`/api/empaques/${id}`, datos);

export const desactivarEmpaque = (id) => api.post(`/api/empaques/${id}/desactivar`);

export const activarEmpaque = (id) => api.post(`/api/empaques/${id}/activar`);

export const listarRangos = ({ productoId } = {}) => api.get(conParametros('/api/empaques/rangos', { productoId }));

// Crea el rango o actualiza el existente para ese producto y empaque.
export const guardarRango = (datos) => api.put('/api/empaques/rangos', datos);

export const eliminarRango = (id) => api.delete(`/api/empaques/rangos/${id}`);
