import { useState } from 'react';
import { crearFactura } from '../api/facturas';
import { ahoraLocal, leerImporte } from '../formato';

const TAMANO_MAXIMO = 5 * 1024 * 1024;
const TIPOS = ['image/jpeg', 'image/png', 'application/pdf'];

// CU-22 Registrar factura de proveedor: datos de la factura y foto o PDF (opcional, se puede adjuntar después).
export default function ModalFactura({ proveedores, proveedorInicial, onCerrar, onGuardada }) {
  const [datos, setDatos] = useState({
    proveedorId: proveedorInicial ? String(proveedorInicial) : '',
    numero: '',
    fecha: ahoraLocal(),
    aPlazo: false,
    vencimiento: '',
    importe: '',
  });
  const [archivo, setArchivo] = useState(null);
  const [error, setError] = useState('');
  const [guardando, setGuardando] = useState(false);

  const cambiar = (campo) => (e) => setDatos({ ...datos, [campo]: e.target.type === 'checkbox' ? e.target.checked : e.target.value });

  const elegirArchivo = (e) => {
    const elegido = e.target.files?.[0] ?? null;
    setError('');
    if (elegido && !TIPOS.includes(elegido.type)) {
      setError('Solo se aceptan fotos JPG o PNG y archivos PDF.');
      e.target.value = '';
      return;
    }
    if (elegido && elegido.size > TAMANO_MAXIMO) {
      setError('El archivo supera los 5 MB.');
      e.target.value = '';
      return;
    }
    setArchivo(elegido);
  };

  // Validación en pantalla (RN-18); la API vuelve a validar todo, incluido el contenido del archivo.
  const validar = (importe) => {
    if (!datos.proveedorId) return 'Elegí el proveedor.';
    if (!datos.numero.trim()) return 'El número de factura es obligatorio.';
    if (!datos.fecha) return 'Ingresá la fecha y hora de la factura.';
    if (!(importe > 0)) return 'El importe debe ser mayor a cero.';
    if (datos.aPlazo && !datos.vencimiento) return 'Ingresá la fecha de vencimiento.';
    if (datos.aPlazo && datos.vencimiento < datos.fecha.slice(0, 10)) return 'El vencimiento no puede ser anterior a la fecha de la factura.';
    return null;
  };

  const guardar = async (e) => {
    e.preventDefault();
    // Se acepta coma o punto decimal; a la API se envía con punto.
    const importe = leerImporte(datos.importe);
    const problema = validar(importe);
    if (problema) {
      setError(problema);
      return;
    }
    setError('');
    setGuardando(true);
    try {
      const creada = await crearFactura({
        proveedorId: Number(datos.proveedorId),
        numero: datos.numero.trim(),
        fecha: datos.fecha,
        vencimiento: datos.aPlazo ? datos.vencimiento : null,
        importe,
        archivo,
      });
      onGuardada(creada);
    } catch (err) {
      setError(err.message);
    } finally {
      setGuardando(false);
    }
  };

  return (
    <>
      <div className="modal d-block" tabIndex="-1" role="dialog" aria-modal="true">
        <div className="modal-dialog modal-dialog-centered">
          <form className="modal-content" onSubmit={guardar} noValidate>
            <div className="modal-header">
              <h2 className="modal-title h5">Nueva factura de proveedor</h2>
              <button type="button" className="btn-close" aria-label="Cerrar" onClick={onCerrar} />
            </div>
            <div className="modal-body">
              {error && <div className="alert alert-danger py-2">{error}</div>}
              <div className="row g-3">
                <div className="col-12">
                  <label htmlFor="proveedor" className="form-label small fw-semibold">Proveedor</label>
                  <select id="proveedor" className="form-select" value={datos.proveedorId} onChange={cambiar('proveedorId')}>
                    <option value="">Elegí…</option>
                    {proveedores.map((p) => (
                      <option key={p.id} value={p.id}>{p.nombre}</option>
                    ))}
                  </select>
                </div>
                <div className="col-5">
                  <label htmlFor="numero" className="form-label small fw-semibold">N.º de factura</label>
                  <input id="numero" className="form-control" value={datos.numero} onChange={cambiar('numero')} />
                </div>
                <div className="col-7">
                  <label htmlFor="fecha" className="form-label small fw-semibold">Fecha y hora</label>
                  <input id="fecha" type="datetime-local" className="form-control" value={datos.fecha} onChange={cambiar('fecha')} />
                </div>
                <div className="col-5">
                  <label htmlFor="importe" className="form-label small fw-semibold">Importe ($)</label>
                  <input id="importe" inputMode="decimal" className="form-control" placeholder="12500,50" value={datos.importe} onChange={cambiar('importe')} />
                </div>
                <div className="col-7">
                  <div className="form-check mt-4">
                    <input id="aPlazo" type="checkbox" className="form-check-input" checked={datos.aPlazo} onChange={cambiar('aPlazo')} />
                    <label htmlFor="aPlazo" className="form-check-label">A plazo (tiene vencimiento)</label>
                  </div>
                </div>
                {datos.aPlazo && (
                  <div className="col-7 offset-5">
                    <label htmlFor="vencimiento" className="form-label small fw-semibold">Vence el</label>
                    <input id="vencimiento" type="date" className="form-control" value={datos.vencimiento} onChange={cambiar('vencimiento')} />
                  </div>
                )}
                <div className="col-12">
                  <label htmlFor="archivo" className="form-label small fw-semibold">Foto o PDF de la factura</label>
                  {/* capture permite sacar la foto directo con la cámara en la tablet o el celular */}
                  <input id="archivo" type="file" className="form-control" accept="image/jpeg,image/png,application/pdf" capture="environment" onChange={elegirArchivo} />
                  <div className="form-text">JPG, PNG o PDF de hasta 5 MB. Si ahora no la tenés, la podés adjuntar después.</div>
                </div>
              </div>
            </div>
            <div className="modal-footer">
              <button type="button" className="btn btn-outline-secondary" onClick={onCerrar}>Cancelar</button>
              <button type="submit" className="btn btn-rancho" disabled={guardando}>
                {guardando ? 'Guardando…' : 'Guardar'}
              </button>
            </div>
          </form>
        </div>
      </div>
      <div className="modal-backdrop show" />
    </>
  );
}
