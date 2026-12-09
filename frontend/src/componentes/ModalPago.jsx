import { useState } from 'react';
import { registrarPago } from '../api/facturas';
import { ahoraLocal, formatoPrecio, leerImporte } from '../formato';

// CU-23 Registrar pago a proveedor: total o parcial, en efectivo o por transferencia (RN-18).
export default function ModalPago({ factura, onCerrar, onGuardado }) {
  const [datos, setDatos] = useState({
    fecha: ahoraLocal(),
    importe: String(factura.saldo).replace('.', ','),
    medio: 'Transferencia',
    referencia: '',
  });
  const [error, setError] = useState('');
  const [guardando, setGuardando] = useState(false);

  const cambiar = (campo) => (e) => setDatos({ ...datos, [campo]: e.target.value });

  const guardar = async (e) => {
    e.preventDefault();
    const importe = leerImporte(datos.importe);
    if (!(importe > 0)) return setError('El importe del pago debe ser mayor a cero.');
    if (importe > factura.saldo) return setError(`El pago no puede superar el saldo (${formatoPrecio(factura.saldo)}).`); // CP-57
    setError('');
    setGuardando(true);
    try {
      onGuardado(
        await registrarPago(factura.id, {
          fecha: datos.fecha,
          importe,
          medio: datos.medio,
          referencia: datos.referencia.trim() || null,
        }),
      );
    } catch (err) {
      setError(err.message);
    } finally {
      setGuardando(false);
    }
  };

  return (
    <>
      <div className="modal d-block" tabIndex="-1" role="dialog" aria-modal="true" style={{ zIndex: 1060 }}>
        <div className="modal-dialog modal-dialog-centered">
          <form className="modal-content" onSubmit={guardar} noValidate>
            <div className="modal-header">
              <h2 className="modal-title h5">Pago de la factura {factura.numero}</h2>
              <button type="button" className="btn-close" aria-label="Cerrar" onClick={onCerrar} />
            </div>
            <div className="modal-body">
              <p className="mb-3">
                {factura.proveedor} · Importe {formatoPrecio(factura.importe)} · Pagado {formatoPrecio(factura.totalPagado)} ·{' '}
                <strong>Saldo {formatoPrecio(factura.saldo)}</strong>
              </p>
              {error && <div className="alert alert-danger py-2">{error}</div>}
              <div className="row g-3">
                <div className="col-6">
                  <label htmlFor="fechaPago" className="form-label small fw-semibold">Fecha y hora</label>
                  <input id="fechaPago" type="datetime-local" className="form-control" value={datos.fecha} onChange={cambiar('fecha')} />
                </div>
                <div className="col-6">
                  <label htmlFor="importePago" className="form-label small fw-semibold">Importe ($)</label>
                  <input id="importePago" inputMode="decimal" className="form-control" value={datos.importe} onChange={cambiar('importe')} />
                </div>
                <div className="col-12">
                  <span className="form-label small fw-semibold d-block">Medio de pago</span>
                  {['Transferencia', 'Efectivo'].map((m) => (
                    <div key={m} className="form-check form-check-inline">
                      <input id={`medio${m}`} type="radio" name="medio" className="form-check-input" value={m} checked={datos.medio === m} onChange={cambiar('medio')} />
                      <label htmlFor={`medio${m}`} className="form-check-label">{m}</label>
                    </div>
                  ))}
                </div>
                <div className="col-12">
                  <label htmlFor="referencia" className="form-label small fw-semibold">Referencia (opcional)</label>
                  <input id="referencia" className="form-control" placeholder="N.º de transferencia, recibo…" value={datos.referencia} onChange={cambiar('referencia')} />
                </div>
              </div>
            </div>
            <div className="modal-footer">
              <button type="button" className="btn btn-outline-secondary" onClick={onCerrar}>Cancelar</button>
              <button type="submit" className="btn btn-rancho" disabled={guardando}>
                {guardando ? 'Guardando…' : 'Registrar pago'}
              </button>
            </div>
          </form>
        </div>
      </div>
      <div className="modal-backdrop show" style={{ zIndex: 1055 }} />
    </>
  );
}
