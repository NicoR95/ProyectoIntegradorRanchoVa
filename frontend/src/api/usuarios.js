import { api } from './cliente';

// ---------- CU-02: usuarios y roles (solo Administrador) ----------
export const listarUsuarios = () => api.get('/api/usuarios');

export const crearUsuario = (datos) => api.post('/api/usuarios', datos);

export const actualizarUsuario = (id, datos) => api.put(`/api/usuarios/${id}`, datos);

export const desactivarUsuario = (id) => api.post(`/api/usuarios/${id}/desactivar`);

export const activarUsuario = (id) => api.post(`/api/usuarios/${id}/activar`);

export const restablecerContrasena = (id, contrasenaTemporal) =>
  api.post(`/api/usuarios/${id}/restablecer-contrasena`, { contrasenaTemporal });
