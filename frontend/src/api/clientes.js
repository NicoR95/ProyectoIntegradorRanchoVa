import { api, conParametros } from './cliente';

// ---------- CU-13: gestión de clientes (Administrador) ----------
export const listarClientes = ({ texto, incluirInactivos } = {}) =>
  api.get(conParametros('/api/clientes', { texto, todos: true, incluirInactivos: incluirInactivos || undefined }));
export const crearClienteCompleto = (datos) => api.post('/api/clientes', datos);
export const actualizarCliente = (id, datos) => api.put(`/api/clientes/${id}`, datos);
export const cambiarEstadoCliente = (id, activo) => api.post(`/api/clientes/${id}/${activo ? 'activar' : 'desactivar'}`);
