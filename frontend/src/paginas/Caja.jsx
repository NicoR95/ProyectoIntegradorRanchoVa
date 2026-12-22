import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { CATEGORIAS_SALIDA, abrirCaja, cerrarCaja, listarCajas, listarSalidas, obtenerCajaActual, registrarSalida } from '../api/ventas';
import { formatoFechaHora, formatoPrecio, leerImporte } from '../formato';

const textoEstado = { Abierta: 'Abierta', Cerrada: 'Cerrada', CerradaConDiferencia: 'Cerrada con diferencia' };

// CU-09 Abrir caja, CU-10 Salidas de caja y CU-11 Cerrar caja y hacer arqueo (RN-07, RN-08)
export default function Caja() {
  const [caja, setCaja] = useState(undefined);
  const [historial, setHistorial] = useState([]);
  const [salidas, setSalidas] = useState([]);
  const [verSalida, setVerSalida] = useState(false);
  const [monto, setMonto] = useState('');
  const [contado, setContado] = useState('');
  const [comentario, setComentario] = useState('');
  const [error, setError] = useState('');
  const [aviso, setAviso] = useState('');

  const cargar = useCallback(async () => {
    try {
      const [actual, lista, deLaCaja] = await Promise.all([obtenerCajaActual(), listarCajas(), listarSalidas()]);
      setCaja(actual);
      setSalidas(deLaCaja);
      setHistorial(lista.filter((c) => c.estado !== 'Abierta'));
    } catch (e) {
      setError(e.message);
    }
  }, []);

  useEffect(() => {
    cargar();
  }, [cargar]);

  const abrir = async (e) => {
    e.preventDefault();
    const inicial = monto === '' ? 0 : leerImporte(monto);
    if (Number.isNaN(inicial) || inicial < 0) return setError('El efectivo inicial no es válido.');
    try {
      await abrirCaja(inicial);
      setMonto('');
      setError('');
      setAviso('Caja abierta. Ya podés vender.');
      await cargar();
    } catch (err) {
      setError(err.message); // CP-70
    }
  };

  const valorContado = contado === '' ? NaN : leerImporte(contado);
  const diferencia = caja && !Number.isNaN(valorContado) ? Math.round((valorContado - caja.efectivoEsperado) * 100) / 100 : null;

  const cerrar = async (e) => {
    e.preventDefault();
    if (Number.isNaN(valorContado)) return setError('Ingresá el efectivo contado.');
    if (diferencia !== 0 && !comentario.trim()) return setError('Hay una diferencia: escribí un comentario para cerrar.'); // CP-07
    try {
      const cerrada = await cerrarCaja(valorContado, comentario.trim() || null);
      setContado('');
      setComentario('');
      setError('');
      setAviso(`Caja cerrada. Diferencia: ${formatoPrecio(cerrada.diferencia)}.`);
      await cargar();
    } catch (err) {
      setError(err.message);
    }
  };

  if (caja === undefined) return <p className="text-secondary">Cargando…</p>;

  return (
    <>
      <h1 className="h4 fw-bold mb-3">Caja</h1>
      {error && <div className="alert alert-danger">{error}</div>}
      {aviso && <div className="alert alert-success py-2">{aviso}</div>}

      {caja === null ? (
        <form className="tarjeta p-3 mb-4" style={{ maxWidth: 420 }} onSubmit={abrir} noValidate>
          <h2 className="h6 fw-bold">Abrir caja</h2>
          <label htmlFor="monto" className="form-label small">Efectivo inicial ($)</label>
          <input id="monto" inputMode="decimal" className="form-control mb-3" placeholder="0" value={monto} onChange={(e) => setMonto(e.target.value)} autoFocus />
          <button type="submit" className="btn btn-rancho w-100">Abrir caja</button>
        </form>
      ) : (
        <div className="row g-3 mb-4">
          <div className="col-md-6">
            <div className="tarjeta p-3 h-100">
              <h2 className="h6 fw-bold">Caja abierta desde {formatoFechaHora(caja.fechaApertura)}</h2>
              <table className="table table-sm mb-2">
                <tbody>
                  <tr><td>Efectivo inicial</td><td className="text-end">{formatoPrecio(caja.montoInicial)}</td></tr>
                  <tr><td>+ Ventas en efectivo</td><td className="text-end">{formatoPrecio(caja.ventasEfectivo)}</td></tr>
                  <tr><td>− Salidas de caja</td><td className="text-end text-danger">{formatoPrecio(caja.salidas)}</td></tr>
                  <tr><td>− Anulaciones en efectivo</td><td className="text-end text-danger">{formatoPrecio(caja.anulacionesEfectivo)}</td></tr>
                  <tr><td>Ventas con débito (POS)</td><td className="text-end">{formatoPrecio(caja.ventasDebito)}</td></tr>
                  <tr><td>Ventas por transferencia</td><td className="text-end">{formatoPrecio(caja.ventasTransferencia)}</td></tr>
                  <tr className="fw-bold"><td>Efectivo esperado</td><td className="text-end">{formatoPrecio(caja.efectivoEsperado)}</td></tr>
                  <tr className="small text-secondary"><td colSpan="2">Débito y transferencia no se cuentan en el cajón (RN-08).</td></tr>
                </tbody>
              </table>
              <div className="d-flex flex-wrap align-items-center gap-2">
                <span className="small text-secondary me-auto">
                  {caja.cantidadVentas} ventas{caja.cantidadAnuladas > 0 && ` · ${caja.cantidadAnuladas} anuladas`}
                </span>
                <Link to="/venta" className="btn btn-sm btn-rancho">Ir a vender</Link>
                <Link to="/ventas" className="btn btn-sm btn-outline-secondary">Ver ventas</Link>
              </div>
            </div>
          </div>
          <div className="col-md-6">
            <form className="tarjeta p-3 h-100" onSubmit={cerrar} noValidate>
              <h2 className="h6 fw-bold">Cerrar caja y hacer arqueo</h2>
              <label htmlFor="contado" className="form-label small">Efectivo contado ($)</label>
              <input id="contado" inputMode="decimal" className="form-control mb-2" value={contado} onChange={(e) => setContado(e.target.value)} />
              {diferencia != null && (
                <p className={`mb-2 fw-semibold ${diferencia === 0 ? 'text-success' : 'text-danger'}`}>
                  Diferencia: {formatoPrecio(diferencia)} {diferencia > 0 ? '(sobra)' : diferencia < 0 ? '(falta)' : ''}
                </p>
              )}
              {diferencia !== 0 && diferencia != null && (
                <>
                  <label htmlFor="comentario" className="form-label small">Comentario (obligatorio con diferencia)</label>
                  <textarea id="comentario" className="form-control mb-2" rows="2" value={comentario} onChange={(e) => setComentario(e.target.value)} />
                </>
              )}
              <button type="submit" className="btn btn-rancho w-100">Cerrar caja</button>
            </form>
          </div>
        </div>
      )}

      {caja && (
        <div className="tarjeta p-3 mb-4">
          <div className="d-flex align-items-center mb-2">
            <h2 className="h6 fw-bold mb-0">Salidas de caja</h2>
            <button type="button" className="btn btn-sm btn-rancho ms-auto" onClick={() => setVerSalida(true)}>
              + Registrar salida
            </button>
          </div>
          {salidas.length === 0 ? (
            <p className="text-secondary small mb-0">Sin salidas en esta caja. Registrá acá el efectivo que sacás del cajón: pagos a proveedores, gastos o retiros.</p>
          ) : (
            <table className="table table-sm align-middle mb-0">
              <thead>
                <tr>
                  <th>Hora</th>
                  <th>Tipo</th>
                  <th>Concepto</th>
                  <th>Usuario</th>
                  <th className="text-end">Importe</th>
                </tr>
              </thead>
              <tbody>
                {salidas.map((s) => (
                  <tr key={s.id}>
                    <td>{formatoFechaHora(s.fecha)}</td>
                    <td>{CATEGORIAS_SALIDA.find((c) => c.valor === s.categoria)?.texto ?? s.categoria}</td>
                    <td>{s.concepto}</td>
                    <td>{s.usuario}</td>
                    <td className="text-end">{formatoPrecio(s.importe)}</td>
                  </tr>
                ))}
                <tr className="fw-bold">
                  <td colSpan="4">Total</td>
                  <td className="text-end">{formatoPrecio(salidas.reduce((t, s) => t + s.importe, 0))}</td>
                </tr>
              </tbody>
            </table>
          )}
        </div>
      )}

      {verSalida && (
        <ModalSalida
          onCerrar={() => setVerSalida(false)}
          onGuardada={async (s) => {
            setVerSalida(false);
            setError('');
            setAviso(`Salida registrada: ${s.concepto} por ${formatoPrecio(s.importe)}.`);
            await cargar();
          }}
        />
      )}

      <h2 className="h6 fw-bold">Cierres anteriores</h2>
      <div className="tarjeta p-0 table-responsive">
        <table className="table table-sm align-middle mb-0">
          <thead>
            <tr>
              <th>Apertura</th>
              <th>Cierre</th>
              <th className="text-end">Ventas</th>
              <th className="text-end">Esperado</th>
              <th className="text-end">Contado</th>
              <th className="text-end">Diferencia</th>
              <th>Estado</th>
            </tr>
          </thead>
          <tbody>
            {historial.length === 0 && (
              <tr>
                <td colSpan="7" className="text-center text-secondary py-3">Todavía no hay cierres.</td>
              </tr>
            )}
            {historial.map((c) => (
              <tr key={c.id} title={c.comentario ?? ''}>
                <td>{formatoFechaHora(c.fechaApertura)}</td>
                <td>{formatoFechaHora(c.fechaCierre)}</td>
                <td className="text-end">{formatoPrecio(c.ventasEfectivo + c.ventasDebito + c.ventasTransferencia)}</td>
                <td className="text-end">{formatoPrecio(c.efectivoEsperado)}</td>
                <td className="text-end">{formatoPrecio(c.efectivoContado)}</td>
                <td className={`text-end ${c.diferencia ? 'text-danger' : ''}`}>{formatoPrecio(c.diferencia)}</td>
                <td>{textoEstado[c.estado]}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </>
  );
}

// CU-10 Registrar salida de caja (Cajero o Administrador, con la caja abierta: RN-07)
function ModalSalida({ onCerrar, onGuardada }) {
  const [datos, setDatos] = useState({ categoria: 'PagoProveedor', concepto: '', importe: '' });
  const [error, setError] = useState('');
  const [enviando, setEnviando] = useState(false);

  const guardar = async (e) => {
    e.preventDefault();
    const importe = leerImporte(datos.importe);
    if (!datos.concepto.trim()) return setError('Escribí el concepto (por ejemplo, «Pago a Puesto 14»).');
    if (Number.isNaN(importe) || importe <= 0) return setError('El importe debe ser mayor a cero.');
    setEnviando(true);
    try {
      onGuardada(await registrarSalida({ categoria: datos.categoria, concepto: datos.concepto.trim(), importe }));
    } catch (err) {
      setError(err.message);
      setEnviando(false);
    }
  };

  return (
    <>
      <div className="modal d-block" tabIndex="-1" role="dialog" aria-modal="true">
        <div className="modal-dialog">
          <form className="modal-content" onSubmit={guardar} noValidate>
            <div className="modal-header">
              <h2 className="modal-title h5">Registrar salida de caja</h2>
              <button type="button" className="btn-close" aria-label="Cerrar" onClick={onCerrar} />
            </div>
            <div className="modal-body">
              {error && <div className="alert alert-danger py-2">{error}</div>}
              <div className="btn-group w-100 mb-3" role="group" aria-label="Tipo de salida">
                {CATEGORIAS_SALIDA.map((c) => (
                  <button key={c.valor} type="button" className={`btn btn-sm ${datos.categoria === c.valor ? 'btn-rancho' : 'btn-outline-secondary'}`} onClick={() => setDatos({ ...datos, categoria: c.valor })}>
                    {c.texto}
                  </button>
                ))}
              </div>
              <label htmlFor="concepto" className="form-label small">Concepto</label>
              <input id="concepto" className="form-control mb-3" maxLength={150} value={datos.concepto} onChange={(e) => setDatos({ ...datos, concepto: e.target.value })} autoFocus />
              <label htmlFor="importeSalida" className="form-label small">Importe ($)</label>
              <input id="importeSalida" inputMode="decimal" className="form-control" value={datos.importe} onChange={(e) => setDatos({ ...datos, importe: e.target.value })} />
              <p className="form-text mb-0">Se descuenta del efectivo esperado al cerrar la caja.</p>
            </div>
            <div className="modal-footer">
              <button type="button" className="btn btn-outline-secondary" onClick={onCerrar}>Cancelar</button>
              <button type="submit" className="btn btn-rancho" disabled={enviando}>{enviando ? 'Guardando…' : 'Registrar salida'}</button>
            </div>
          </form>
        </div>
      </div>
      <div className="modal-backdrop show" />
    </>
  );
}
