const pesos = new Intl.NumberFormat('es-UY', { minimumFractionDigits: 0, maximumFractionDigits: 2 });
const kilos = new Intl.NumberFormat('es-UY', { minimumFractionDigits: 1, maximumFractionDigits: 3 });
const porcentaje = new Intl.NumberFormat('es-UY', { minimumFractionDigits: 1, maximumFractionDigits: 1 });

export const formatoPrecio = (valor) => (valor == null ? '—' : `$ ${pesos.format(valor)}`);

export const formatoCantidad = (valor, unidad) =>
  unidad === 'Kg' ? `${kilos.format(valor)} kg` : `${Math.trunc(valor)} u`;

export const formatoMargen = (valor) => (valor == null ? '—' : `${porcentaje.format(valor)} %`);

const fechaHora = new Intl.DateTimeFormat('es-UY', { dateStyle: 'short', timeStyle: 'short' });

export const formatoFechaHora = (valor) => (valor ? fechaHora.format(new Date(valor)) : '—');

// RUT de 12 dígitos con el formato habitual: 21 000327 001 7
export const formatoRut = (rut) =>
  rut && rut.length === 12 ? `${rut.slice(0, 2)} ${rut.slice(2, 8)} ${rut.slice(8, 11)} ${rut.slice(11)}` : rut;

// "2026-12-10" → "10/12/2026" (sin pasar por Date, para que la zona horaria no cambie el día)
export const formatoFecha = (valor) => {
  if (!valor) return '—';
  const [a, m, d] = valor.slice(0, 10).split('-');
  return `${d}/${m}/${a}`;
};

// Fecha y hora local para un campo <input type="datetime-local">: "2026-12-08T19:30"
export const ahoraLocal = () => {
  const ahora = new Date();
  ahora.setMinutes(ahora.getMinutes() - ahora.getTimezoneOffset());
  return ahora.toISOString().slice(0, 16);
};

export const textoEstadoFactura = { Pendiente: 'Pendiente', PagoParcial: 'Pago parcial', Pagada: 'Pagada' };

// Lee un importe escrito a mano. Acepta "12.500,50", "12500,50" y "12500.50".
// Si hay coma, la coma es el decimal y los puntos separan miles (como se escribe en Uruguay).
// Si no hay coma, un único punto seguido de 1 o 2 dígitos es decimal; si no, los puntos separan miles.
export function leerImporte(texto) {
  const t = String(texto ?? '').trim().replace(/\s|\$/g, '');
  if (!t) return NaN;
  let normal;
  if (t.includes(',')) normal = t.replace(/\./g, '').replace(',', '.');
  else if (/^\d+\.\d{1,2}$/.test(t)) normal = t;
  else normal = t.replace(/\./g, '');
  return /^\d+(\.\d+)?$/.test(normal) ? Number(normal) : NaN;
}
