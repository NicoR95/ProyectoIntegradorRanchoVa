import { useCallback, useEffect, useMemo, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { listarProductos } from '../api/catalogo';
import { ajustarStock, listarMovimientos } from '../api/stock';
import { formatoCantidad, formatoFechaHora } from '../formato';

const TIPOS = {
  Ingreso: { texto: 'Ingreso', color: 'success' },
  Venta: { texto: 'Venta', color: 'primary' },
  Merma: { texto: 'Merma', color: 'warning' },
  Ajuste: { texto: 'Ajuste', color: 'info' },
  AnulacionVenta: { texto: 'Anulación', color: 'secondary' },
};
const TURNOS = { Apertura: 'apertura', MediaTarde: 'media tarde', Cierre: 'cierre' };

const aISO = (d) => `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
const haceDias = (n) => {
  const d = new Date();
  d.setDate(d.getDate() - n);
  return aISO(d);
};
const conSigno = (n, unidad) => `${n > 0 ? '+' : n < 0 ? '−' : ''}${formatoCantidad(Math.abs(n), unidad)}`;

// CU-19 Consultar movimientos de stock y CU-18 Registrar ajuste de inventario (solo Administrador).
export default function Movimientos() {
  const [parametros] = useSearchParams();
  const productoInicial = parametros.get('producto') ?? ''; // desde Alertas de stock: «Ver movimientos»
  const [productos, setProductos] = useState([]);
  const [filtros, setFiltros] = useState({ productoId: productoInicial, tipo: '', desde: haceDias(productoInicial ? 30 : 7), hasta: aISO(new Date()) });
  const [movimientos, setMovimientos] = useState([]);
  const [cargando, setCargando] = useState(true);
  const [error, setError] = useState('');
  const [ajustando, setAjustando] = useState(null); // null | producto (o {} para elegirlo)
  const [aviso, setAviso] = useState('');

  const cargarProductos = useCallback(
    () => listarProductos({ incluirInactivos: true }).then((l) => setProductos(l.sort((a, b) => a.nombre.localeCompare(b.nombre)))),
    [],
  );

  const buscar = useCallback(async () => {
    setCargando(true);
    setError('');
    try {
      setMovimientos(
        await listarMovimientos({
          productoId: filtros.productoId || undefined,
          tipo: filtros.tipo || undefined,
          desde: filtros.desde || undefined,
          hasta: filtros.hasta || undefined,
        }),
      );
    } catch (e) {
      setError(e.message);
    } finally {
      setCargando(false);
    }
  }, [filtros]);

  useEffect(() => {
    cargarProductos().catch((e) => setError(e.message));
  }, [cargarProductos]);

  useEffect(() => {
    buscar();
  }, [buscar]);

  const cambiar = (campo) => (e) => setFiltros({ ...filtros, [campo]: e.target.value });
  const elegido = productos.find((p) => String(p.id) === String(filtros.productoId));

  // Resumen del período por tipo de movimiento.
  const resumen = useMemo(() => {
    const r = {};
    movimientos.forEach((m) => (r[m.tipo] = (r[m.tipo] ?? 0) + 1));
    return r;
  }, [movimientos]);

  const alAjustar = (resultado, producto) => {
    setAjustando(null);
    setAviso(
      resultado.huboCambios
        ? `Ajuste registrado en ${producto.nombre}: ${conSigno(resultado.diferencia, producto.unidad)} (stock ${formatoCantidad(resultado.stockActual, producto.unidad)}).`
        : `${producto.nombre}: lo contado coincide con lo registrado, no se generó movimiento.`, // CP-36
    );
    cargarProductos();
    buscar();
  };

  return (
    <>
      <div className="d-flex flex-wrap align-items-center gap-2 mb-3">
        <h1 className="h4 fw-bold mb-0 me-auto">Stock y movimientos</h1>
        <button type="button" className="btn btn-rancho" onClick={() => setAjustando(elegido ?? {})}>
          Ajustar stock tras un conteo
        </button>
      </div>

      {aviso && <div className="alert alert-success py-2">{aviso}</div>}
      {error && <div className="alert alert-danger py-2">{error}</div>}

      <div className="tarjeta mb-3">
        <div className="row g-2 align-items-end">
          <div className="col-md-4">
            <label htmlFor="producto" className="form-label small fw-semibold">Producto</label>
            <select id="producto" className="form-select" value={filtros.productoId} onChange={cambiar('productoId')}>
              <option value="">Todos</option>
              {productos.map((p) => (
                <option key={p.id} value={p.id}>{p.nombre}{p.activo ? '' : ' (inactivo)'}</option>
              ))}
            </select>
          </div>
          <div className="col-md-2">
            <label htmlFor="tipo" className="form-label small fw-semibold">Tipo</label>
            <select id="tipo" className="form-select" value={filtros.tipo} onChange={cambiar('tipo')}>
              <option value="">Todos</option>
              {Object.entries(TIPOS).map(([valor, t]) => (
                <option key={valor} value={valor}>{t.texto}</option>
              ))}
            </select>
          </div>
          <div className="col-6 col-md-2">
            <label htmlFor="desde" className="form-label small fw-semibold">Desde</label>
            <input id="desde" type="date" className="form-control" value={filtros.desde} onChange={cambiar('desde')} />
          </div>
          <div className="col-6 col-md-2">
            <label htmlFor="hasta" className="form-label small fw-semibold">Hasta</label>
            <input id="hasta" type="date" className="form-control" value={filtros.hasta} onChange={cambiar('hasta')} />
          </div>
          <div className="col-md-2 d-flex gap-1 flex-wrap">
            {[
              ['Hoy', 0],
              ['7 días', 7],
              ['30 días', 30],
            ].map(([texto, dias]) => (
              <button key={texto} type="button" className="btn btn-sm btn-outline-secondary" onClick={() => setFiltros({ ...filtros, desde: haceDias(dias), hasta: aISO(new Date()) })}>
                {texto}
              </button>
            ))}
          </div>
        </div>
        {elegido && (
          <div className="small mt-2">
            Stock actual de {elegido.nombre}: <span className="fw-semibold">{formatoCantidad(elegido.stockActual, elegido.unidad)}</span>
            {elegido.stockActual < 0 && <span className="badge text-bg-danger ms-2">Negativo: conviene contar y ajustar</span>}
          </div>
        )}
      </div>

      <div className="tarjeta">
        <div className="d-flex flex-wrap gap-2 mb-2">
          {Object.entries(resumen).map(([tipo, n]) => (
            <span key={tipo} className={`badge text-bg-${TIPOS[tipo]?.color ?? 'light'}`}>
              {TIPOS[tipo]?.texto ?? tipo}: {n}
            </span>
          ))}
        </div>
        <div className="table-responsive">
          <table className="table table-sm align-middle mb-0">
            <thead>
              <tr>
                <th>Fecha</th>
                <th>Producto</th>
                <th>Tipo</th>
                <th className="text-end">Cantidad</th>
                <th className="text-end">Stock resultante</th>
                <th>Detalle</th>
                <th>Usuario</th>
              </tr>
            </thead>
            <tbody>
              {cargando && (
                <tr>
                  <td colSpan={7} className="text-secondary">Cargando…</td>
                </tr>
              )}
              {!cargando && movimientos.length === 0 && (
                <tr>
                  <td colSpan={7} className="text-secondary">No hay movimientos con esos filtros.</td>
                </tr>
              )}
              {!cargando &&
                movimientos.map((m) => (
                  <tr key={m.id}>
                    <td className="text-nowrap">{formatoFechaHora(m.fecha)}</td>
                    <td>{m.producto}</td>
                    <td>
                      <span className={`badge text-bg-${TIPOS[m.tipo]?.color ?? 'light'}`}>{TIPOS[m.tipo]?.texto ?? m.tipo}</span>
                    </td>
                    <td className={`text-end fw-semibold ${m.cantidad < 0 ? 'text-danger' : 'text-success'}`}>{conSigno(m.cantidad, m.unidad)}</td>
                    <td className={`text-end ${m.stockResultante < 0 ? 'text-danger' : ''}`}>{formatoCantidad(m.stockResultante, m.unidad)}</td>
                    <td className="small">
                      {m.detalle}
                      {m.turno && <span className="text-secondary"> · turno {TURNOS[m.turno]}</span>}
                      {m.piezas != null && <span className="text-secondary"> · {m.piezas} piezas</span>}
                      {m.ventaNumero && <span className="text-secondary"> · venta N.º {m.ventaNumero}</span>}
                    </td>
                    <td className="small">{m.usuario}</td>
                  </tr>
                ))}
            </tbody>
          </table>
        </div>
        {movimientos.length >= 500 && <p className="small text-secondary mt-2 mb-0">Se muestran los 500 más recientes: acotá las fechas para ver el resto.</p>}
      </div>

      {ajustando && <ModalAjuste inicial={ajustando} productos={productos.filter((p) => p.activo)} onCerrar={() => setAjustando(null)} onAjustado={alAjustar} />}
    </>
  );
}

// CU-18: el Administrador ingresa lo que contó y el motivo; el sistema registra la diferencia.
function ModalAjuste({ inicial, productos, onCerrar, onAjustado }) {
  const [productoId, setProductoId] = useState(inicial.id ? String(inicial.id) : '');
  const [contado, setContado] = useState('');
  const [motivo, setMotivo] = useState('Conteo de inventario');
  const [error, setError] = useState('');
  const [guardando, setGuardando] = useState(false);

  const producto = productos.find((p) => String(p.id) === productoId);
  const n = Number(contado.trim().replace(',', '.'));
  const diferencia = producto && contado.trim() !== '' && !Number.isNaN(n) ? Math.round((n - producto.stockActual) * 1000) / 1000 : null;

  const guardar = async (e) => {
    e.preventDefault();
    if (!producto) return setError('Elegí el producto.');
    if (contado.trim() === '' || Number.isNaN(n) || n < 0) return setError('Ingresá el stock contado (0 o más).');
    if (producto.unidad === 'Unidad' && !Number.isInteger(n)) return setError('Este producto se cuenta en unidades enteras.');
    if (!motivo.trim()) return setError('El ajuste requiere un motivo (RN-09).');
    setGuardando(true);
    setError('');
    try {
      onAjustado(await ajustarStock({ productoId: producto.id, stockContado: n, motivo: motivo.trim() }), producto);
    } catch (err) {
      setError(err.message);
      setGuardando(false);
    }
  };

  return (
    <>
      <div className="modal d-block" tabIndex="-1" role="dialog" aria-modal="true">
        <div className="modal-dialog modal-dialog-centered">
          <form className="modal-content" onSubmit={guardar} noValidate>
            <div className="modal-header">
              <h2 className="modal-title h5">Ajustar stock tras un conteo</h2>
              <button type="button" className="btn-close" aria-label="Cerrar" onClick={onCerrar} />
            </div>
            <div className="modal-body">
              {error && <div className="alert alert-danger py-2">{error}</div>}
              <div className="mb-3">
                <label htmlFor="ajuste-producto" className="form-label small fw-semibold">Producto</label>
                <select id="ajuste-producto" className="form-select" value={productoId} onChange={(e) => setProductoId(e.target.value)}>
                  <option value="">Elegí…</option>
                  {productos.map((p) => (
                    <option key={p.id} value={p.id}>{p.nombre}</option>
                  ))}
                </select>
              </div>
              {producto && (
                <div className="row g-3">
                  <div className="col-6">
                    <div className="small text-secondary">Stock registrado</div>
                    <div className="fs-5 fw-semibold">{formatoCantidad(producto.stockActual, producto.unidad)}</div>
                  </div>
                  <div className="col-6">
                    <label htmlFor="contado" className="form-label small fw-semibold">Stock contado ({producto.unidad === 'Kg' ? 'kg' : 'unidades'})</label>
                    <input id="contado" inputMode="decimal" className="form-control" value={contado} onChange={(e) => setContado(e.target.value)} autoFocus />
                  </div>
                  <div className="col-12">
                    <label htmlFor="motivo" className="form-label small fw-semibold">Motivo</label>
                    <input id="motivo" className="form-control" value={motivo} onChange={(e) => setMotivo(e.target.value)} maxLength={180} />
                  </div>
                  {diferencia !== null && (
                    <div className="col-12">
                      Diferencia:{' '}
                      <span className={`fw-bold ${diferencia < 0 ? 'text-danger' : diferencia > 0 ? 'text-success' : 'text-secondary'}`}>
                        {diferencia === 0 ? 'ninguna (no se registra movimiento)' : conSigno(diferencia, producto.unidad)}
                      </span>
                    </div>
                  )}
                </div>
              )}
            </div>
            <div className="modal-footer">
              <button type="button" className="btn btn-outline-secondary" onClick={onCerrar}>Cancelar</button>
              <button type="submit" className="btn btn-rancho" disabled={guardando}>{guardando ? 'Guardando…' : 'Registrar ajuste'}</button>
            </div>
          </form>
        </div>
      </div>
      <div className="modal-backdrop show" />
    </>
  );
}
