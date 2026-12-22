import { api, conParametros } from './cliente';

// ---------- CU-26: promociones, cupones y convenios (RN-22) ----------
export const listarDescuentos = (tipo) => api.get(conParametros('/api/descuentos', { tipo }));
export const crearDescuento = (datos) => api.post('/api/descuentos', datos);
export const actualizarDescuento = (id, datos) => api.put(`/api/descuentos/${id}`, datos);
export const cambiarEstadoDescuento = (id, activo) => api.post(`/api/descuentos/${id}/${activo ? 'activar' : 'desactivar'}`);

// Días de la semana como suma de valores (lunes 1 … domingo 64). 0 = todos los días.
export const DIAS = [
  ['Lun', 1],
  ['Mar', 2],
  ['Mié', 4],
  ['Jue', 8],
  ['Vie', 16],
  ['Sáb', 32],
  ['Dom', 64],
];
export const textoDias = (dias) => (!dias || dias === 127 ? 'Todos los días' : DIAS.filter(([, v]) => dias & v).map(([t]) => t).join(', '));
