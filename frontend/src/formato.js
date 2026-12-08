const pesos = new Intl.NumberFormat('es-UY', { minimumFractionDigits: 0, maximumFractionDigits: 2 });
const kilos = new Intl.NumberFormat('es-UY', { minimumFractionDigits: 1, maximumFractionDigits: 3 });
const porcentaje = new Intl.NumberFormat('es-UY', { minimumFractionDigits: 1, maximumFractionDigits: 1 });

export const formatoPrecio = (valor) => (valor == null ? '—' : `$ ${pesos.format(valor)}`);

export const formatoCantidad = (valor, unidad) =>
  unidad === 'Kg' ? `${kilos.format(valor)} kg` : `${Math.trunc(valor)} u`;

export const formatoMargen = (valor) => (valor == null ? '—' : `${porcentaje.format(valor)} %`);

const fechaHora = new Intl.DateTimeFormat('es-UY', { dateStyle: 'short', timeStyle: 'short' });

export const formatoFechaHora = (valor) => (valor ? fechaHora.format(new Date(valor)) : '—');
