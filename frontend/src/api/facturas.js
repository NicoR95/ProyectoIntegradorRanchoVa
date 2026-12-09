import { api, conParametros } from './cliente';

// ---------- CU-22 y CU-23: facturas y pagos a proveedores (solo Administrador) ----------
export const listarFacturas = ({ proveedorId, estado, soloVencidas, desde, hasta } = {}) =>
  api.get(conParametros('/api/facturas', { proveedorId, estado, soloVencidas: soloVencidas || undefined, desde, hasta }));

export const obtenerFactura = (id) => api.get(`/api/facturas/${id}`);

// Se envía como formulario porque puede llevar la foto o el PDF.
// El importe va como texto con punto decimal ("12500.50"): así lo interpreta la API sin importar la configuración regional.
export function crearFactura({ proveedorId, numero, fecha, vencimiento, importe, archivo }) {
  const formulario = new FormData();
  formulario.append('proveedorId', String(proveedorId));
  formulario.append('numero', numero);
  formulario.append('fecha', fecha);
  if (vencimiento) formulario.append('vencimiento', vencimiento);
  formulario.append('importe', String(importe));
  if (archivo) formulario.append('archivo', archivo);
  return api.post('/api/facturas', formulario);
}

export function adjuntarArchivoFactura(id, archivo) {
  const formulario = new FormData();
  formulario.append('archivo', archivo);
  return api.post(`/api/facturas/${id}/archivo`, formulario);
}

// Devuelve una URL local (blob) para ver la foto o el PDF en una pestaña nueva.
export const urlArchivoFactura = (id) => api.archivo(`/api/facturas/${id}/archivo`);

export const registrarPago = (id, datos) => api.post(`/api/facturas/${id}/pagos`, datos);
