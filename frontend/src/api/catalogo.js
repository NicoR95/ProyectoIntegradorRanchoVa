import { api, conParametros } from './cliente';

// ---------- CU-03: categorías ----------
export const listarCategorias = (incluirInactivas = false) =>
  api.get(conParametros('/api/categorias', { incluirInactivas }));

export const crearCategoria = (nombre) => api.post('/api/categorias', { nombre });

// ---------- CU-03: productos ----------
export const listarProductos = ({ texto, categoriaId, incluirInactivos } = {}) =>
  api.get(conParametros('/api/productos', { texto, categoriaId, incluirInactivos }));

export const crearProducto = (datos) => api.post('/api/productos', datos);

export const actualizarProducto = (id, datos) => api.put(`/api/productos/${id}`, datos);

export const desactivarProducto = (id) => api.post(`/api/productos/${id}/desactivar`);

export const activarProducto = (id) => api.post(`/api/productos/${id}/activar`);

// CP-49 y CP-50: búsqueda exacta por el código que lee el lector de código de barras.
export const obtenerProductoPorCodigo = (codigo) =>
  api.get(`/api/productos/codigo/${encodeURIComponent(codigo.trim())}`);
