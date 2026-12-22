import { useCallback, useEffect, useState } from 'react';
import { anularVenta, listarVentas, obtenerComprobante } from '../api/ventas';
import { useAuth } from '../auth/AuthContext';
import ImprimirComprobante from '../componentes/Comprobante';
import { formatoFechaHora, formatoPrecio } from '../formato';

const textoMedio = { Efectivo: 'Efectivo', Debito: 'Débito', Transferencia: 'Transferencia' };
const hoy = () => new Date().toLocaleDateString('sv-SE'); // "2026-12-09" en la hora local
const MOTIVOS = ['Cobro duplicado', 'Error en la carga de productos', 'Medio de pago equivocado', 'Devolución del cliente'];

// Ventas registradas, con reimpresión (CU-07, CP-75) y anulación por el Administrador (CU-08, RN-06)
export default function Ventas() {
  const { esAdministrador } = useAuth();
  const [ventas, setVentas] = useState([]);
  const [filtro, setFiltro] = useState({ desde: hoy(), hasta: hoy(), estado: 'todas' });
  const [cargando, setCargando] = useState(true);
  const [error, setError] = useState('');
  const [aviso, setAviso] = useState('');
  const [comprobante, setComprobante] = useState(null);
  const [aAnular, setAAnular] = useState(null);

  const cargar = useCallback(async () => {
    setCargando(true);
    try {
      setVentas(await listarVentas({ desde: filtro.desde, hasta: filtro.hasta }));
      setError('');
    } catch (e) {
      setError(e.message);
    } finally {
      setCargando(false);
    }
  }, [filtro.desde, filtro.hasta]);

  useEffect(() => {
    cargar();
  }, [cargar]);

  const reimprimir = async (numero) => {
    try {
      setComprobante(await obtenerComprobante(numero));
    } catch (e) {
      setError(e.message);
    }
  };

  const visibles = ventas.filter((v) => filtro.estado === 'todas' || (filtro.estado === 'anuladas' ? v.estado === 'Anulada' : v.estado !== 'Anulada'));
  const confirmadas = ventas.filter((v) => v.estado !== 'Anulada');
  const anuladas = ventas.filter((v) => v.estado === 'Anulada');

  return (
    <>
      <h1 className="h4 fw-bold mb-3">Ventas</h1>
      <div className="d-flex flex-wrap gap-2 align-items-end mb-3">
        <div>
          <label htmlFor="vDesde" className="form-label small mb-1">Desde</label>
          <input id="vDesde" type="date" className="form-control" value={filtro.desde} onChange={(e) => setFiltro({ ...filtro, desde: e.target.value })} />
        </div>
        <div>
          <label htmlFor="vHasta" className="form-label small mb-1">Hasta</label>
          <input id="vHasta" type="date" className="form-control" value={filtro.hasta} onChange={(e) => setFiltro({ ...filtro, hasta: e.target.value })} />
        </div>
        <div className="btn-group" role="group" aria-label="Estado">
          {[
            ['todas', 'Todas'],
            ['confirmadas', 'Confirmadas'],
            ['anuladas', `Anuladas (${anuladas.length})`],
          ].map(([valor, texto]) => (
            <button key={valor} type="button" className={`btn ${filtro.estado === valor ? 'btn-rancho' : 'btn-outline-secondary'}`} onClick={() => setFiltro({ ...filtro, estado: valor })}>
              {texto}
            </button>
          ))}
        </div>
      </div>
      {error && <div className="alert alert-danger">{error}</div>}
      {aviso && <div className="alert alert-success py-2">{aviso}</div>}

      <div className="tarjeta p-0 table-responsive">
        <table className="table align-middle mb-0">
          <thead>
            <tr>
              <th>N.º</th>
              <th>Fecha</th>
              <th>Cajero</th>
              <th>Cliente</th>
              <th>Pago</th>
              <th className="text-end">Total</th>
              <th />
            </tr>
          </thead>
          <tbody>
            {!cargando && visibles.length === 0 && (
              <tr>
                <td colSpan="7" className="text-center text-secondary py-4">No hay ventas en esas fechas.</td>
              </tr>
            )}
            {visibles.map((v) => {
              const anulada = v.estado === 'Anulada';
              return (
                <tr key={v.numero} className={anulada ? 'table-secondary' : ''}>
                  <td>
                    {v.numero}
                    {v.paraRevision && !anulada && <span className="badge text-bg-warning ms-2" title="Algún producto quedó con stock negativo (RN-01)">Revisar</span>}
                    {anulada && (
                      <span className="badge text-bg-danger ms-2" title={`${formatoFechaHora(v.fechaAnulacion)} · ${v.motivoAnulacion}`}>
                        Anulada
                      </span>
                    )}
                  </td>
                  <td>{formatoFechaHora(v.fecha)}</td>
                  <td>{v.cajero}</td>
                  <td>{v.cliente ?? 'Consumidor final'}</td>
                  <td>{textoMedio[v.medio]}</td>
                  <td className={`text-end fw-semibold ${anulada ? 'text-decoration-line-through text-secondary' : ''}`}>{formatoPrecio(v.total)}</td>
                  <td className="text-end text-nowrap">
                    <button type="button" className="btn btn-sm btn-outline-secondary" onClick={() => reimprimir(v.numero)}>
                      Reimprimir
                    </button>
                    {esAdministrador && !anulada && (
                      <button type="button" className="btn btn-sm btn-outline-danger ms-1" onClick={() => setAAnular(v)}>
                        Anular
                      </button>
                    )}
                  </td>
                </tr>
              );
            })}
          </tbody>
        </table>
      </div>
      <p className="text-secondary small mt-2">
        {confirmadas.length} ventas · Total {formatoPrecio(confirmadas.reduce((t, v) => t + v.total, 0))}
        {anuladas.length > 0 && ` · ${anuladas.length} anuladas por ${formatoPrecio(anuladas.reduce((t, v) => t + v.total, 0))} (no suman)`}
      </p>

      {comprobante && <ImprimirComprobante comprobante={comprobante} reimpresion onImpreso={() => setComprobante(null)} />}
      {aAnular && (
        <ModalAnular
          venta={aAnular}
          onCerrar={() => setAAnular(null)}
          onAnulada={async (v) => {
            setAAnular(null);
            setAviso(`Venta N.º ${v.numero} anulada. El stock se repuso${v.medio === 'Efectivo' ? ` y se descontaron ${formatoPrecio(v.total)} del efectivo de la caja` : ''}.`);
            await cargar();
          }}
        />
      )}
    </>
  );
}

// CU-08: el motivo es obligatorio (RN-06). Requiere la caja abierta: el importe se devuelve desde ahí.
function ModalAnular({ venta, onCerrar, onAnulada }) {
  const [motivo, setMotivo] = useState('');
  const [error, setError] = useState('');
  const [enviando, setEnviando] = useState(false);

  const confirmar = async (e) => {
    e.preventDefault();
    if (!motivo.trim()) return setError('Escribí o elegí el motivo de la anulación.');
    setEnviando(true);
    try {
      onAnulada(await anularVenta(venta.numero, motivo.trim()));
    } catch (err) {
      setError(err.message);
      setEnviando(false);
    }
  };

  return (
    <>
      <div className="modal d-block" tabIndex="-1" role="dialog" aria-modal="true">
        <div className="modal-dialog">
          <form className="modal-content" onSubmit={confirmar} noValidate>
            <div className="modal-header">
              <h2 className="modal-title h5">Anular venta N.º {venta.numero}</h2>
              <button type="button" className="btn-close" aria-label="Cerrar" onClick={onCerrar} />
            </div>
            <div className="modal-body">
              <p className="mb-2">
                {formatoFechaHora(venta.fecha)} · {venta.cajero} · <strong>{formatoPrecio(venta.total)}</strong> ({textoMedio[venta.medio]})
              </p>
              <div className="alert alert-warning small py-2">
                La venta no se borra: queda <strong>Anulada</strong>, se repone el stock de sus productos y el importe se descuenta de la caja abierta.
              </div>
              {error && <div className="alert alert-danger py-2">{error}</div>}
              <div className="d-flex flex-wrap gap-1 mb-2">
                {MOTIVOS.map((m) => (
                  <button key={m} type="button" className={`btn btn-sm ${motivo === m ? 'btn-secondary' : 'btn-outline-secondary'}`} onClick={() => setMotivo(m)}>
                    {m}
                  </button>
                ))}
              </div>
              <label htmlFor="motivoAnulacion" className="form-label small">Motivo (obligatorio)</label>
              <textarea id="motivoAnulacion" className="form-control" rows="2" maxLength={200} value={motivo} onChange={(e) => setMotivo(e.target.value)} autoFocus />
            </div>
            <div className="modal-footer">
              <button type="button" className="btn btn-outline-secondary" onClick={onCerrar}>Volver</button>
              <button type="submit" className="btn btn-danger" disabled={enviando}>{enviando ? 'Anulando…' : 'Anular venta'}</button>
            </div>
          </form>
        </div>
      </div>
      <div className="modal-backdrop show" />
    </>
  );
}
