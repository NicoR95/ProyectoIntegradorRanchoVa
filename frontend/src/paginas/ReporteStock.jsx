import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { createPortal } from 'react-dom';
import { listarCategorias } from '../api/catalogo';
import { reporteStock } from '../api/reportes';
import { obtenerDatosComercio } from '../api/ventas';
import { formatoCantidad, formatoPrecio } from '../formato';

const aISO = (d) => d.toLocaleDateString('sv-SE');
const hoy = new Date();
const inicioMes = aISO(new Date(hoy.getFullYear(), hoy.getMonth(), 1));

const ESTADOS = {
  Negativo: { texto: 'Negativo', clase: 'text-bg-danger' },
  BajoMinimo: { texto: 'Bajo mínimo', clase: 'text-bg-warning' },
  Normal: { texto: 'Normal', clase: 'text-bg-light border' },
};
const VISTAS = [
  ['todos', 'Todos'],
  ['faltantes', 'Faltantes'],
  ['mermas', 'Con mermas'],
  ['sinCosto', 'Sin costo'],
];
const cant = (l, n) => formatoCantidad(n, l.unidad);

// CU-17 Generar reporte de stock (RF-12): existencias valorizadas, faltantes y mermas del período.
export default function ReporteStock() {
  const [filtro, setFiltro] = useState({ desde: inicioMes, hasta: aISO(hoy), categoriaId: '', incluirInactivos: false });
  const [vista, setVista] = useState('todos');
  const [texto, setTexto] = useState('');
  const [reporte, setReporte] = useState(null);
  const [categorias, setCategorias] = useState([]);
  const [comercio, setComercio] = useState(null);
  const [orden, setOrden] = useState({ campo: 'categoria', asc: true });
  const [imprimiendo, setImprimiendo] = useState(false);
  const [cargando, setCargando] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => {
    listarCategorias().then(setCategorias).catch(() => setCategorias([]));
    obtenerDatosComercio().then(setComercio).catch(() => setComercio(null));
  }, []);

  const cargar = useCallback(async () => {
    setCargando(true);
    try {
      setReporte(await reporteStock({ ...filtro, categoriaId: filtro.categoriaId || undefined, incluirInactivos: filtro.incluirInactivos || undefined }));
      setError('');
    } catch (e) {
      setError(e.message);
    } finally {
      setCargando(false);
    }
  }, [filtro]);

  useEffect(() => {
    cargar();
  }, [cargar]);

  const lineas = useMemo(() => {
    if (!reporte) return [];
    const t = texto.trim().toLowerCase();
    const filtradas = reporte.lineas.filter((l) => {
      if (t && !`${l.codigo} ${l.nombre}`.toLowerCase().includes(t)) return false;
      if (vista === 'faltantes') return l.estado !== 'Normal';
      if (vista === 'mermas') return l.mermas > 0;
      if (vista === 'sinCosto') return l.costoReferencia == null;
      return true;
    });
    const { campo, asc } = orden;
    return [...filtradas].sort((a, b) => {
      const va = a[campo];
      const vb = b[campo];
      const r = typeof va === 'string' ? va.localeCompare(vb) || a.nombre.localeCompare(b.nombre) : (va ?? -1) - (vb ?? -1);
      return asc ? r : -r;
    });
  }, [reporte, texto, vista, orden]);

  const ordenarPor = (campo) => setOrden((o) => ({ campo, asc: o.campo === campo ? !o.asc : typeof reporte?.lineas[0]?.[campo] === 'string' }));
  const Titulo = ({ campo, children, derecha }) => (
    <th className={`${derecha ? 'text-end' : ''} ordenable`} onClick={() => ordenarPor(campo)} role="button">
      {children} {orden.campo === campo ? (orden.asc ? '▲' : '▼') : ''}
    </th>
  );

  const exportar = () => {
    const encabezado = ['Código', 'Producto', 'Categoría', 'Unidad', 'Stock', 'Mínimo', 'Costo', 'Precio', 'Valor a costo', 'Valor a precio', 'Ingresos', 'Ventas', 'Mermas', 'Ajustes', 'Anulaciones', 'Costo mermas', 'Estado'];
    const num = (n) => (n == null ? '' : String(n).replace('.', ','));
    const filas = lineas.map((l) => [l.codigo, l.nombre, l.categoria, l.unidad, num(l.stockActual), num(l.stockMinimo), num(l.costoReferencia), num(l.precioVenta), num(l.valorCosto), num(l.valorVenta), num(l.ingresos), num(l.ventas), num(l.mermas), num(l.ajustes), num(l.anulaciones), num(l.costoMermas), ESTADOS[l.estado].texto]);
    const csv = [encabezado, ...filas].map((f) => f.map((c) => `"${String(c).replaceAll('"', '""')}"`).join(';')).join('\r\n');
    const enlace = document.createElement('a');
    enlace.href = URL.createObjectURL(new Blob(['\ufeff' + csv], { type: 'text/csv;charset=utf-8' }));
    enlace.download = `reporte-stock_${filtro.desde}_${filtro.hasta}.csv`;
    enlace.click();
    URL.revokeObjectURL(enlace.href);
  };

  const r = reporte?.resumen;

  return (
    <>
      <div className="d-flex flex-wrap align-items-center gap-2 mb-3">
        <h1 className="h4 fw-bold mb-0 me-auto">Reporte de stock</h1>
        <button type="button" className="btn btn-outline-secondary" onClick={exportar} disabled={!lineas.length}>Exportar a Excel (CSV)</button>
        <button type="button" className="btn btn-rancho" onClick={() => setImprimiendo(true)} disabled={!lineas.length}>Imprimir</button>
      </div>

      <div className="tarjeta mb-3">
        <div className="row g-2 align-items-end">
          <div className="col-6 col-md-2">
            <label htmlFor="rsDesde" className="form-label small mb-1">Desde</label>
            <input id="rsDesde" type="date" className="form-control" value={filtro.desde} onChange={(e) => setFiltro({ ...filtro, desde: e.target.value })} />
          </div>
          <div className="col-6 col-md-2">
            <label htmlFor="rsHasta" className="form-label small mb-1">Hasta</label>
            <input id="rsHasta" type="date" className="form-control" value={filtro.hasta} onChange={(e) => setFiltro({ ...filtro, hasta: e.target.value })} />
          </div>
          <div className="col-md-3">
            <label htmlFor="rsCategoria" className="form-label small mb-1">Categoría</label>
            <select id="rsCategoria" className="form-select" value={filtro.categoriaId} onChange={(e) => setFiltro({ ...filtro, categoriaId: e.target.value })}>
              <option value="">Todas</option>
              {categorias.map((c) => (
                <option key={c.id} value={c.id}>{c.nombre}</option>
              ))}
            </select>
          </div>
          <div className="col-md-3">
            <label htmlFor="rsTexto" className="form-label small mb-1">Buscar producto</label>
            <input id="rsTexto" className="form-control" placeholder="Nombre o código" value={texto} onChange={(e) => setTexto(e.target.value)} />
          </div>
          <div className="col-md-2">
            <div className="form-check mb-2">
              <input id="rsInactivos" type="checkbox" className="form-check-input" checked={filtro.incluirInactivos} onChange={(e) => setFiltro({ ...filtro, incluirInactivos: e.target.checked })} />
              <label htmlFor="rsInactivos" className="form-check-label small">Incluir inactivos</label>
            </div>
          </div>
        </div>
      </div>

      {error && <div className="alert alert-danger">{error}</div>}

      {r && (
        <div className="row g-3 mb-3">
          <Indicador titulo="Stock valorizado a costo" valor={formatoPrecio(r.valorCosto)} detalle={`${r.productos} productos`} />
          <Indicador titulo="Stock valorizado a precio" valor={formatoPrecio(r.valorVenta)} detalle={`Margen potencial ${formatoPrecio(r.valorVenta - r.valorCosto)}`} />
          <Indicador titulo="Faltantes" valor={r.bajoMinimo + r.negativos} detalle={`${r.bajoMinimo} bajo mínimo · ${r.negativos} negativos`} alerta={r.bajoMinimo + r.negativos > 0} onClick={() => setVista('faltantes')} />
          <Indicador titulo="Mermas del período" valor={formatoPrecio(r.costoMermas)} detalle="valorizadas al costo de referencia" alerta={r.costoMermas > 0} onClick={() => setVista('mermas')} />
        </div>
      )}
      {r?.sinCosto > 0 && (
        <div className="alert alert-light border small py-2">
          {r.sinCosto} productos no tienen costo de referencia (todavía no tuvieron un ingreso confirmado): no suman al valor a costo.{' '}
          <button type="button" className="btn btn-sm btn-link p-0 align-baseline" onClick={() => setVista('sinCosto')}>Ver cuáles</button>
        </div>
      )}

      <div className="nav nav-tabs mb-2" role="tablist">
        {VISTAS.map(([valor, txt]) => (
          <button key={valor} type="button" role="tab" aria-selected={vista === valor} className={`nav-link ${vista === valor ? 'active' : ''}`} onClick={() => setVista(valor)}>
            {txt}
          </button>
        ))}
      </div>

      <div className="tarjeta p-0 table-responsive">
        <table className="table table-sm table-hover align-middle mb-0">
          <thead>
            <tr>
              <Titulo campo="nombre">Producto</Titulo>
              <Titulo campo="categoria">Categoría</Titulo>
              <Titulo campo="stockActual" derecha>Stock</Titulo>
              <Titulo campo="stockMinimo" derecha>Mínimo</Titulo>
              <Titulo campo="valorCosto" derecha>Valor a costo</Titulo>
              <Titulo campo="ingresos" derecha>Ingresos</Titulo>
              <Titulo campo="ventas" derecha>Ventas</Titulo>
              <Titulo campo="mermas" derecha>Mermas</Titulo>
              <Titulo campo="ajustes" derecha>Ajustes</Titulo>
              <Titulo campo="estado">Estado</Titulo>
            </tr>
          </thead>
          <tbody>
            {!cargando && lineas.length === 0 && (
              <tr>
                <td colSpan="10" className="text-center text-secondary py-4">No hay productos para mostrar con esos filtros.</td>
              </tr>
            )}
            {lineas.map((l) => (
              <tr key={l.productoId} className={l.activo ? '' : 'text-secondary'}>
                <td>
                  <div className="fw-semibold">{l.nombre}</div>
                  <small className="text-secondary">{l.codigo}{!l.activo && ' · inactivo'}</small>
                </td>
                <td>{l.categoria}</td>
                <td className={`text-end ${l.stockActual < 0 ? 'text-danger fw-semibold' : ''}`}>{cant(l, l.stockActual)}</td>
                <td className="text-end text-secondary">{cant(l, l.stockMinimo)}</td>
                <td className="text-end">{l.costoReferencia == null ? <span className="text-secondary">sin costo</span> : formatoPrecio(l.valorCosto)}</td>
                <td className="text-end">{l.ingresos ? cant(l, l.ingresos) : '—'}</td>
                <td className="text-end">{l.ventas ? cant(l, l.ventas - l.anulaciones) : '—'}</td>
                <td className={`text-end ${l.mermas ? 'text-danger' : ''}`}>{l.mermas ? cant(l, l.mermas) : '—'}</td>
                <td className="text-end">{l.ajustes ? `${l.ajustes > 0 ? '+' : ''}${cant(l, l.ajustes)}` : '—'}</td>
                <td><span className={`badge ${ESTADOS[l.estado].clase}`}>{ESTADOS[l.estado].texto}</span></td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <p className="text-secondary small mt-2">
        {lineas.length} productos · Ventas netas de anulaciones · Valor a costo = stock × costo del último ingreso (RN-02); el stock negativo no suma.
      </p>

      {imprimiendo && reporte && <ImprimirReporte reporte={reporte} lineas={lineas} comercio={comercio} onImpreso={() => setImprimiendo(false)} />}
    </>
  );
}

function Indicador({ titulo, valor, detalle, alerta, onClick }) {
  return (
    <div className="col-6 col-lg-3">
      <div className={`tarjeta h-100 ${onClick ? 'tarjeta-clic' : ''}`} onClick={onClick} role={onClick ? 'button' : undefined}>
        <div className="small text-secondary">{titulo}</div>
        <div className={`fs-4 fw-bold ${alerta ? 'text-danger' : ''}`}>{valor}</div>
        <div className="small text-secondary">{detalle}</div>
      </div>
    </div>
  );
}

// Reporte en hoja A4 (mismo mecanismo que la lista de precios)
function ImprimirReporte({ reporte, lineas, comercio, onImpreso }) {
  const alTerminar = useRef(onImpreso);
  alTerminar.current = onImpreso;

  useEffect(() => {
    const espera = setTimeout(() => {
      window.print();
      alTerminar.current?.();
    }, 150);
    return () => clearTimeout(espera);
  }, []);

  const destino = document.getElementById('area-impresion');
  if (!destino) return null;
  const fecha = (iso) => iso.split('-').reverse().join('/');
  const r = reporte.resumen;

  return createPortal(
    <div className="hoja-a4 reporte">
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'baseline' }}>
        <h1>Reporte de stock · {comercio?.nombreFantasia ?? 'RanchoVa!'}</h1>
        <span style={{ fontSize: '9pt' }}>Período {fecha(reporte.desde)} al {fecha(reporte.hasta)}</span>
      </div>
      <p style={{ fontSize: '9.5pt', margin: '2mm 0 3mm' }}>
        Valor a costo {formatoPrecio(r.valorCosto)} · Valor a precio {formatoPrecio(r.valorVenta)} · Faltantes {r.bajoMinimo + r.negativos} · Mermas {formatoPrecio(r.costoMermas)}
      </p>
      <table>
        <thead>
          <tr>
            <th>Producto</th>
            <th className="der">Stock</th>
            <th className="der">Mín.</th>
            <th className="der">Valor costo</th>
            <th className="der">Ingresos</th>
            <th className="der">Ventas</th>
            <th className="der">Mermas</th>
            <th>Estado</th>
          </tr>
        </thead>
        <tbody>
          {lineas.map((l) => (
            <tr key={l.productoId}>
              <td>{l.nombre}</td>
              <td className="der">{cant(l, l.stockActual)}</td>
              <td className="der">{cant(l, l.stockMinimo)}</td>
              <td className="der">{l.costoReferencia == null ? '—' : formatoPrecio(l.valorCosto)}</td>
              <td className="der">{l.ingresos ? cant(l, l.ingresos) : '—'}</td>
              <td className="der">{l.ventas ? cant(l, l.ventas - l.anulaciones) : '—'}</td>
              <td className="der">{l.mermas ? cant(l, l.mermas) : '—'}</td>
              <td>{ESTADOS[l.estado].texto}</td>
            </tr>
          ))}
        </tbody>
      </table>
      <p style={{ fontSize: '8pt', marginTop: '3mm' }}>Generado el {new Date(reporte.generado).toLocaleString('es-UY')} · RanchoVa!</p>
    </div>,
    destino,
  );
}
