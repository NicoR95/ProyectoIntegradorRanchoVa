import { crearFactura } from '../api/facturas';
import { asociarFacturaIngreso, marcarIngresoSinFactura } from '../api/ingresos';
import { formatoFecha, formatoPrecio, leerImporte, textoEstadoFactura } from '../formato';

// Cuatro situaciones posibles de la factura de un ingreso (CU-22, RN-21).
export const MODOS_FACTURA = [
  { valor: 'nueva', texto: 'Cargarla ahora' },
  { valor: 'existente', texto: 'Ya está cargada' },
  { valor: 'despues', texto: 'La trae después' },
  { valor: 'no', texto: 'No corresponde' },
];

export const facturaInicial = (modo = 'nueva') => ({ modo, numero: '', importe: '', vencimiento: '', archivo: null, facturaId: '' });

export function validarFactura(f) {
  if (f.modo === 'nueva') {
    if (!f.numero.trim()) return 'Factura: ingresá el número.';
    if (f.importe.trim() && !(leerImporte(f.importe) > 0)) return 'Factura: el importe no es válido.';
  }
  if (f.modo === 'existente' && !f.facturaId) return 'Factura: elegí cuál es.';
  return null;
}

// Aplica la opción elegida a un ingreso ya registrado. Si es nueva, primero se crea la factura y después se asocia.
export async function aplicarFactura(ingreso, f, totalSugerido) {
  if (f.modo === 'nueva') {
    const importe = f.importe.trim() ? leerImporte(f.importe) : totalSugerido;
    const factura = await crearFactura({
      proveedorId: ingreso.proveedorId,
      numero: f.numero.trim(),
      fecha: String(ingreso.fecha).slice(0, 10),
      vencimiento: f.vencimiento || null,
      importe,
      archivo: f.archivo,
    });
    return asociarFacturaIngreso(ingreso.id, factura.id);
  }
  if (f.modo === 'existente') return asociarFacturaIngreso(ingreso.id, Number(f.facturaId));
  if (f.modo === 'no') return marcarIngresoSinFactura(ingreso.id);
  return ingreso; // la trae después: queda como pendiente
}

// Campos de la factura dentro del ingreso (solo Administrador).
export function CamposFactura({ valor, onCambiar, facturas, totalSugerido, conDespues = true }) {
  const cambiar = (campo) => (e) => onCambiar({ ...valor, [campo]: e.target.value });
  const modos = conDespues ? MODOS_FACTURA : MODOS_FACTURA.filter((m) => m.valor !== 'despues');

  return (
    <>
      <div className="btn-group flex-wrap mb-3" role="group" aria-label="Factura del ingreso">
        {modos.map((m) => (
          <button key={m.valor} type="button" className={`btn btn-sm ${valor.modo === m.valor ? 'btn-rancho' : 'btn-outline-secondary'}`} onClick={() => onCambiar({ ...valor, modo: m.valor })}>
            {m.texto}
          </button>
        ))}
      </div>

      {valor.modo === 'nueva' && (
        <div className="row g-2">
          <div className="col-md-3">
            <label htmlFor="fNumero" className="form-label small fw-semibold">Número</label>
            <input id="fNumero" className="form-control" value={valor.numero} onChange={cambiar('numero')} />
          </div>
          <div className="col-md-3">
            <label htmlFor="fImporte" className="form-label small fw-semibold">Importe ($)</label>
            <input id="fImporte" inputMode="decimal" className="form-control" placeholder={totalSugerido > 0 ? String(totalSugerido).replace('.', ',') : ''} value={valor.importe} onChange={cambiar('importe')} />
            {totalSugerido > 0 && !valor.importe && <div className="form-text">Vacío = total del ingreso ({formatoPrecio(totalSugerido)}).</div>}
          </div>
          <div className="col-md-3">
            <label htmlFor="fVence" className="form-label small fw-semibold">Vencimiento (opcional)</label>
            <input id="fVence" type="date" className="form-control" value={valor.vencimiento} onChange={cambiar('vencimiento')} />
          </div>
          <div className="col-md-3">
            <label htmlFor="fArchivo" className="form-label small fw-semibold">Foto o PDF (opcional)</label>
            <input id="fArchivo" type="file" accept="image/jpeg,image/png,application/pdf" capture="environment" className="form-control" onChange={(e) => onCambiar({ ...valor, archivo: e.target.files?.[0] ?? null })} />
          </div>
        </div>
      )}

      {valor.modo === 'existente' &&
        (facturas.length === 0 ? (
          <p className="text-secondary small mb-0">Este proveedor no tiene facturas cargadas.</p>
        ) : (
          <select className="form-select" value={valor.facturaId} onChange={cambiar('facturaId')} aria-label="Factura ya cargada">
            <option value="">Elegí la factura…</option>
            {facturas.map((f) => (
              <option key={f.id} value={f.id}>
                N.º {f.numero} · {formatoFecha(f.fecha)} · {formatoPrecio(f.importe)} · {textoEstadoFactura[f.estado] ?? f.estado}
              </option>
            ))}
          </select>
        ))}

      {valor.modo === 'despues' && <p className="text-secondary small mb-0">El ingreso queda con la factura pendiente; la cargás desde Ingresos cuando llegue.</p>}
      {valor.modo === 'no' && <p className="text-secondary small mb-0">Por ejemplo, un productor que no factura. El ingreso no queda como pendiente.</p>}
    </>
  );
}
