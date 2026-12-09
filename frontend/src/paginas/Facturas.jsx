import { useCallback, useEffect, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { listarFacturas } from '../api/facturas';
import { listarProveedores } from '../api/proveedores';
import ModalDetalleFactura from '../componentes/ModalDetalleFactura';
import ModalFactura from '../componentes/ModalFactura';
import ModalPago from '../componentes/ModalPago';
import { formatoFecha, formatoFechaHora, formatoPrecio, textoEstadoFactura } from '../formato';

const colorEstado = { Pendiente: 'text-bg-warning', PagoParcial: 'text-bg-info', Pagada: 'text-bg-success' };

// CU-22 y CU-23: facturas de proveedores y sus pagos (solo Administrador)
export default function Facturas() {
  const [parametros] = useSearchParams();
  const [proveedores, setProveedores] = useState([]);
  const [facturas, setFacturas] = useState([]);
  const [filtro, setFiltro] = useState({
    proveedorId: parametros.get('proveedorId') ?? '',
    estado: '',
    soloVencidas: false,
    desde: '',
    hasta: '',
  });
  const [cargando, setCargando] = useState(true);
  const [error, setError] = useState('');
  const [nueva, setNueva] = useState(false);
  const [detalle, setDetalle] = useState(null);
  const [pago, setPago] = useState(null);

  useEffect(() => {
    listarProveedores({ incluirInactivos: true }).then(setProveedores).catch((e) => setError(e.message));
  }, []);

  const cargar = useCallback(async () => {
    setCargando(true);
    try {
      setFacturas(await listarFacturas(filtro));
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

  const cambiar = (campo) => (e) => setFiltro({ ...filtro, [campo]: e.target.type === 'checkbox' ? e.target.checked : e.target.value });

  // Después de pagar o adjuntar: actualiza la lista y el detalle abierto.
  const alActualizar = async (factura) => {
    setPago(null);
    setDetalle((actual) => (actual ? factura : null));
    await cargar();
  };

  const totalImporte = facturas.reduce((t, f) => t + f.importe, 0);
  const totalSaldo = facturas.reduce((t, f) => t + f.saldo, 0);

  return (
    <>
      <div className="d-flex align-items-center mb-3">
        <h1 className="h4 fw-bold mb-0 me-auto">Facturas de proveedores</h1>
        <button type="button" className="btn btn-rancho" onClick={() => setNueva(true)}>
          + Nueva factura
        </button>
      </div>

      <div className="d-flex flex-wrap gap-2 align-items-end mb-3">
        <div>
          <label htmlFor="fProveedor" className="form-label small mb-1">Proveedor</label>
          <select id="fProveedor" className="form-select" value={filtro.proveedorId} onChange={cambiar('proveedorId')}>
            <option value="">Todos</option>
            {proveedores.map((p) => (
              <option key={p.id} value={p.id}>{p.nombre}</option>
            ))}
          </select>
        </div>
        <div>
          <label htmlFor="fEstado" className="form-label small mb-1">Estado</label>
          <select id="fEstado" className="form-select" value={filtro.estado} onChange={cambiar('estado')}>
            <option value="">Todos</option>
            <option value="Pendiente">Pendiente</option>
            <option value="PagoParcial">Pago parcial</option>
            <option value="Pagada">Pagada</option>
          </select>
        </div>
        <div>
          <label htmlFor="fDesde" className="form-label small mb-1">Desde</label>
          <input id="fDesde" type="date" className="form-control" value={filtro.desde} onChange={cambiar('desde')} />
        </div>
        <div>
          <label htmlFor="fHasta" className="form-label small mb-1">Hasta</label>
          <input id="fHasta" type="date" className="form-control" value={filtro.hasta} onChange={cambiar('hasta')} />
        </div>
        <div className="form-check form-switch ms-2 mb-2">
          <input id="fVencidas" type="checkbox" className="form-check-input" checked={filtro.soloVencidas} onChange={cambiar('soloVencidas')} />
          <label htmlFor="fVencidas" className="form-check-label">Solo vencidas</label>
        </div>
      </div>

      {error && <div className="alert alert-danger">{error}</div>}

      <div className="tarjeta p-0 table-responsive">
        <table className="table align-middle mb-0">
          <thead>
            <tr>
              <th>Fecha</th>
              <th>Proveedor</th>
              <th>N.º</th>
              <th>Vence</th>
              <th className="text-end">Importe</th>
              <th className="text-end">Saldo</th>
              <th>Estado</th>
              <th />
            </tr>
          </thead>
          <tbody>
            {!cargando && facturas.length === 0 && (
              <tr>
                <td colSpan="8" className="text-center text-secondary py-4">No hay facturas para mostrar.</td>
              </tr>
            )}
            {facturas.map((f) => (
              <tr key={f.id}>
                <td>{formatoFechaHora(f.fecha)}</td>
                <td>{f.proveedor}</td>
                <td>
                  {f.numero}
                  {f.tieneArchivo && <span className="ms-1" title="Tiene foto o PDF adjunto">📎</span>}
                </td>
                <td className={f.vencida ? 'text-danger fw-semibold' : ''}>{formatoFecha(f.vencimiento)}</td>
                <td className="text-end">{formatoPrecio(f.importe)}</td>
                <td className="text-end">{formatoPrecio(f.saldo)}</td>
                <td>
                  <span className={`badge ${colorEstado[f.estado]}`}>{textoEstadoFactura[f.estado]}</span>
                  {f.vencida && <span className="badge text-bg-danger ms-1">Vencida</span>}
                </td>
                <td className="text-end text-nowrap">
                  <button type="button" className="btn btn-sm btn-outline-secondary me-1" onClick={() => setDetalle(f)}>
                    Ver
                  </button>
                  {f.saldo > 0 && (
                    <button type="button" className="btn btn-sm btn-outline-secondary" onClick={() => setPago(f)}>
                      Pagar
                    </button>
                  )}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <p className="text-secondary small mt-2">
        {facturas.length} facturas · Importe total {formatoPrecio(totalImporte)} · <strong>Saldo pendiente {formatoPrecio(totalSaldo)}</strong>
      </p>

      {nueva && (
        <ModalFactura
          proveedores={proveedores.filter((p) => p.activo)}
          proveedorInicial={filtro.proveedorId}
          onCerrar={() => setNueva(false)}
          onGuardada={async () => {
            setNueva(false);
            await cargar();
          }}
        />
      )}
      {detalle && (
        <ModalDetalleFactura factura={detalle} onCerrar={() => setDetalle(null)} onPagar={setPago} onActualizada={alActualizar} />
      )}
      {pago && <ModalPago factura={pago} onCerrar={() => setPago(null)} onGuardado={alActualizar} />}
    </>
  );
}
