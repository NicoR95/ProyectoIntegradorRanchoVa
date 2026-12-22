import { api } from './cliente';

// ---------- RF-16: canal interno (avisos, tareas, cambios de precio y novedades) ----------
export const listarAvisos = () => api.get('/api/avisos');
export const crearAviso = (datos) => api.post('/api/avisos', datos);
export const completarAviso = (id) => api.post(`/api/avisos/${id}/completar`);
export const reabrirAviso = (id) => api.post(`/api/avisos/${id}/reabrir`);
export const fijarAviso = (id, valor) => api.post(`/api/avisos/${id}/fijar?valor=${valor}`);
export const archivarAviso = (id) => api.post(`/api/avisos/${id}/archivar`);
