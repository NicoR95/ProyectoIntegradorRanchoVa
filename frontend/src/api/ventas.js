import { api, conParametros } from './cliente';

// ---------- CU-07: ventas y comprobante interno ----------
const conAviso = (r) => {
  window.dispatchEvent(new Event('stock-cambiado')); // actualiza las alertas de stock (CU-12)
  return r;
};

export const registrarVenta = (datos) => api.post('/api/ventas', datos).then(conAviso);

// RN-22: calcula los descuentos antes de cobrar (no guarda nada).
export const cotizarVenta = (datos) => api.post('/api/ventas/cotizar', datos);

export const listarVentas = ({ cajaId, desde, hasta } = {}) => api.get(conParametros('/api/ventas', { cajaId, desde, hasta }));

// CU-08: solo el Administrador; el servidor rechaza al Cajero (CP-05).
export const anularVenta = (numero, motivo) => api.post(`/api/ventas/${numero}/anular`, { motivo }).then(conAviso);

export const obtenerComprobante = (numero) => api.get(`/api/ventas/${numero}/comprobante`);

// ---------- CU-09 y CU-11: caja ----------
// Devuelve null si no hay caja abierta (la API responde 204 sin contenido).
export const obtenerCajaActual = () => api.get('/api/caja/actual');

export const listarCajas = () => api.get('/api/caja');

export const abrirCaja = (montoInicial) => api.post('/api/caja/abrir', { montoInicial });

export const cerrarCaja = (efectivoContado, comentario) => api.post('/api/caja/cerrar', { efectivoContado, comentario });

// ---------- CU-10: salidas de caja ----------
export const CATEGORIAS_SALIDA = [
  { valor: 'PagoProveedor', texto: 'Pago a proveedor' },
  { valor: 'Gasto', texto: 'Gasto del local' },
  { valor: 'Retiro', texto: 'Retiro del dueño' },
  { valor: 'Otro', texto: 'Otro' },
];

export const listarSalidas = () => api.get('/api/caja/salidas');

export const registrarSalida = (datos) => api.post('/api/caja/salidas', datos);

// ---------- Clientes: búsqueda y alta rápida ----------
export const buscarClientes = (texto) => api.get(conParametros('/api/clientes', { texto }));

export const crearCliente = (datos) => api.post('/api/clientes', datos);

// ---------- CU-25: datos del comercio ----------
export const obtenerDatosComercio = () => api.get('/api/comercio');

export const actualizarDatosComercio = (datos) => api.put('/api/comercio', datos);
