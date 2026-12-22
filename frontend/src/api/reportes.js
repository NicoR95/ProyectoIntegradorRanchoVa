import { api, conParametros } from './cliente';

// CU-17: reporte de stock (solo Administrador)
export const reporteStock = ({ desde, hasta, categoriaId, incluirInactivos } = {}) =>
  api.get(conParametros('/api/reportes/stock', { desde, hasta, categoriaId, incluirInactivos }));
