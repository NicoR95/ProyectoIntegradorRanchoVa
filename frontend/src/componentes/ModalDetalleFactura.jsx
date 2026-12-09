import { useState } from 'react';
import { adjuntarArchivoFactura, urlArchivoFactura } from '../api/facturas';
import { formatoFecha, formatoFechaHora, formatoPrecio, textoEstadoFactura } from '../formato';

// Detalle de una factura de proveedor: datos, archivo adjunto y pagos registrados (CU-22 y CU-23).
export default function ModalDetalleFactura({ factura, onCerrar, onPagar, onActualizada }) {
  const [error, setError] = useState('');
  const [subiendo, setSubiendo] = useState(false);

  // Abre la foto o el PDF en una pestaña nueva. Se pide con la sesión porque el archivo está protegido.
  const verArchivo = async () => {
    const pestana = window.open('', '_blank');
    try {
      const url = await urlArchivoFactura(factura.id);
      if (pestana) pestana.location.href = url;
      else window.location.assign(url);
    } catch (e) {
      pestana?.close();
      setError(e.message);
    }
  };

  // CU-22 flujo 3b: adjuntar o reemplazar el archivo.
  const adjuntar = async (e) => {
    const archivo = e.target.files?.[0];
    e.target.value = '';
    if (!archivo) return;
    setSubiendo(true);
    try {
      onActualizada(await adjuntarArchivoFactura(factura.id, archivo));
      setError('');
    } catch (err) {
      setError(err.message);
    } finally {
      setSubiendo(false);
    }
  };

  return (
    <>
      <div className="modal d-block" tabIndex="-1" role="dialog" aria-modal="true">
        <div className="modal-dialog modal-dialog-centered modal-lg">
          <div className="modal-content">
            <div className="modal-header">
              <h2 className="modal-title h5">
                Factura {factura.numero} · {factura.proveedor}
              </h2>
              <button type="button" className="btn-close" aria-label="Cerrar" onClick={onCerrar} />
            </div>
            <div className="modal-body">
              {error && <div className="alert alert-danger py-2">{error}</div>}
              <div className="row g-2 mb-3">
                <div className="col-4"><small className="text-secondary d-block">Fecha</small>{formatoFechaHora(factura.fecha)}</div>
                <div className="col-4"><small className="text-secondary d-block">Vencimiento</small>{formatoFecha(factura.vencimiento)}</div>
                <div className="col-4">
                  <small className="text-secondary d-block">Estado</small>
                  {textoEstadoFactura[factura.estado]}
                  {factura.vencida && <span className="badge text-bg-danger ms-2">Vencida</span>}
                </div>
                <div className="col-4"><small className="text-secondary d-block">Importe</small>{formatoPrecio(factura.importe)}</div>
                <div className="col-4"><small className="text-secondary d-block">Pagado</small>{formatoPrecio(factura.totalPagado)}</div>
                <div className="col-4"><small className="text-secondary d-block">Saldo</small><strong>{formatoPrecio(factura.saldo)}</strong></div>
              </div>

              <div className="d-flex align-items-center gap-2 mb-3">
                {factura.tieneArchivo ? (
                  <button type="button" className="btn btn-sm btn-outline-secondary" onClick={verArchivo}>
                    Ver factura ({factura.archivoNombre})
                  </button>
                ) : (
                  <span className="text-secondary small">Sin foto ni PDF adjunto.</span>
                )}
                <label className="btn btn-sm btn-outline-secondary mb-0">
                  {subiendo ? 'Subiendo…' : factura.tieneArchivo ? 'Reemplazar archivo' : 'Adjuntar archivo'}
                  <input type="file" hidden accept="image/jpeg,image/png,application/pdf" onChange={adjuntar} disabled={subiendo} />
                </label>
              </div>

              <h3 className="h6 fw-bold">Pagos</h3>
              {factura.pagos.length === 0 ? (
                <p className="text-secondary small">Todavía no se registraron pagos.</p>
              ) : (
                <table className="table table-sm">
                  <thead>
                    <tr>
                      <th>Fecha</th>
                      <th>Medio</th>
                      <th>Referencia</th>
                      <th className="text-end">Importe</th>
                    </tr>
                  </thead>
                  <tbody>
                    {factura.pagos.map((p) => (
                      <tr key={p.id}>
                        <td>{formatoFechaHora(p.fecha)}</td>
                        <td>{p.medio}</td>
                        <td>{p.referencia ?? '—'}</td>
                        <td className="text-end">{formatoPrecio(p.importe)}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              )}
            </div>
            <div className="modal-footer">
              <button type="button" className="btn btn-outline-secondary" onClick={onCerrar}>Cerrar</button>
              {factura.saldo > 0 && (
                <button type="button" className="btn btn-rancho" onClick={() => onPagar(factura)}>
                  Registrar pago
                </button>
              )}
            </div>
          </div>
        </div>
      </div>
      <div className="modal-backdrop show" />
    </>
  );
}
