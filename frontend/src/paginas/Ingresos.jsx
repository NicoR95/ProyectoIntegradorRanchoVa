import { useCallback, useEffect, useState } from 'react';
import { Link, useLocation } from 'react-router-dom';
import { useAuth } from '../auth/AuthContext';
import { CamposFactura, aplicarFactura, facturaInicial, validarFactura } from '../componentes/FacturaIngreso';
import { listarFacturas } from '../api/facturas';
import { completarCostosIngreso, listarIngresos } from '../api/ingresos';
import { listarProveedores } from '../api/proveedores';
import { formatoCantidad, formatoFechaHora, formatoPrecio, leerImporte, textoOrigen } from '../formato';

// CU-05: lista de ingresos de mercadería. El Administrador ve costos y completa lo que quedó pendiente
// (costos y factura, RN-21); el Cajero ve lo recibido, sin costos.
export default function Ingresos() {
  const ubicacion = useLocation();
  const { esAdministrador } = useAuth();
  const [vista, setVista] = useState('todos');
  const [costosDe, setCostosDe] = useState(null);
  const [facturaDe, setFacturaDe] = useState(null);
  const [aviso, setAviso] = useState('');
  const [proveedores, setProveedores] = useState([]);
  const [ingresos, setIngresos] = useState([]);
  const [filtro, setFiltro] = useState({ proveedorId: '', desde: '', hasta: '' });
  const [abierto, setAbierto] = useState(ubicacion.state?.registrado ?? null);
  const [cargando, setCargando] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => {
    listarProveedores({ incluirInactivos: true }).then(setProveedores).catch((e) => setError(e.message));
  }, []);

  const cargar = useCallback(async () => {
    setCargando(true);
    try {
      setIngresos(await listarIngresos(filtro));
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

  const cambiar = (campo) => (e) => setFiltro({ ...filtro, [campo]: e.target.value });

  const conCostosPendientes = ingresos.filter((i) => i.estado === 'CostosPendientes');
  const conFacturaPendiente = ingresos.filter((i) => i.facturaPendiente);
  const visibles = vista === 'costos' ? conCostosPendientes : vista === 'factura' ? conFacturaPendiente : ingresos;

  const alCompletar = (texto) => {
    setCostosDe(null);
    setFacturaDe(null);
    setAviso(texto);
    cargar();
  };

  return (
    <>
      <div className="d-flex align-items-center mb-3">
        <h1 className="h4 fw-bold mb-0 me-auto">Ingresos de mercadería</h1>
        <Link to="/ingresos/nuevo" className="btn btn-rancho">+ Nuevo ingreso</Link>
      </div>

      {ubicacion.state?.registrado && !aviso && (
        <div className="alert alert-success py-2">
          {ubicacion.state.pendienteCostos
            ? 'Ingreso registrado: el stock ya está actualizado. Queda pendiente hasta que el administrador lo revise y lo confirme.'
            : 'Ingreso registrado: el stock y los costos ya están actualizados.'}
        </div>
      )}
      {ubicacion.state?.avisoFactura && !aviso && <div className="alert alert-warning py-2">{ubicacion.state.avisoFactura}</div>}
      {aviso && <div className="alert alert-success py-2">{aviso}</div>}

      {esAdministrador && (
        <div className="btn-group btn-group-sm mb-3" role="group" aria-label="Filtrar ingresos">
          {[
            ['todos', 'Todos', null],
            ['costos', 'Por confirmar', conCostosPendientes.length],
            ['factura', 'Factura pendiente', conFacturaPendiente.length],
          ].map(([valor, texto, n]) => (
            <button key={valor} type="button" className={`btn ${vista === valor ? 'btn-secondary' : 'btn-outline-secondary'}`} onClick={() => setVista(valor)}>
              {texto}
              {n > 0 && <span className="badge text-bg-warning ms-2">{n}</span>}
            </button>
          ))}
        </div>
      )}

      <div className="d-flex flex-wrap gap-2 align-items-end mb-3">
        <div>
          <label htmlFor="iProveedor" className="form-label small mb-1">Proveedor</label>
          <select id="iProveedor" className="form-select" value={filtro.proveedorId} onChange={cambiar('proveedorId')}>
            <option value="">Todos</option>
            {proveedores.map((p) => (
              <option key={p.id} value={p.id}>{p.nombre}</option>
            ))}
          </select>
        </div>
        <div>
          <label htmlFor="iDesde" className="form-label small mb-1">Desde</label>
          <input id="iDesde" type="date" className="form-control" value={filtro.desde} onChange={cambiar('desde')} />
        </div>
        <div>
          <label htmlFor="iHasta" className="form-label small mb-1">Hasta</label>
          <input id="iHasta" type="date" className="form-control" value={filtro.hasta} onChange={cambiar('hasta')} />
        </div>
      </div>

      {error && <div className="alert alert-danger">{error}</div>}

      <div className="tarjeta p-0 table-responsive">
        <table className="table align-middle mb-0">
          <thead>
            <tr>
              <th>Fecha</th>
              <th>Proveedor</th>
              <th>Origen</th>
              <th>Factura</th>
              <th>Estado</th>
              {esAdministrador && <th className="text-end">Total</th>}
              <th />
            </tr>
          </thead>
          <tbody>
            {!cargando && visibles.length === 0 && (
              <tr>
                <td colSpan="7" className="text-center text-secondary py-4">No hay ingresos para mostrar.</td>
              </tr>
            )}
            {visibles.map((i) => (
              <FilaIngreso
                key={i.id}
                ingreso={i}
                verCostos={esAdministrador}
                abierto={abierto === i.id}
                onAlternar={() => setAbierto(abierto === i.id ? null : i.id)}
                onCostos={() => setCostosDe(i)}
                onFactura={() => setFacturaDe(i)}
              />
            ))}
          </tbody>
        </table>
      </div>
      <p className="text-secondary small mt-2">
        {visibles.length} ingresos{esAdministrador && <> · Total {formatoPrecio(visibles.reduce((t, i) => t + i.total, 0))}</>}
      </p>

      {costosDe && <ModalCostos ingreso={costosDe} onCerrar={() => setCostosDe(null)} onListo={() => alCompletar(`Ingreso de ${costosDe.proveedor} confirmado: se actualizó el costo de referencia.`)} />}
      {facturaDe && <ModalFactura ingreso={facturaDe} onCerrar={() => setFacturaDe(null)} onListo={() => alCompletar(`Factura del ingreso de ${facturaDe.proveedor} actualizada.`)} />}
    </>
  );
}

function FilaIngreso({ ingreso, verCostos, abierto, onAlternar, onCostos, onFactura }) {
  const pendienteCostos = ingreso.estado === 'CostosPendientes';
  return (
    <>
      <tr>
        <td>{formatoFechaHora(ingreso.fecha)}</td>
        <td>{ingreso.proveedor}</td>
        <td>{textoOrigen[ingreso.origen]}</td>
        <td>{ingreso.facturaNumero ? `N.º ${ingreso.facturaNumero}` : ingreso.sinFactura ? <span className="text-secondary">No corresponde</span> : <span className="badge text-bg-light border">Pendiente</span>}</td>
        <td>{pendienteCostos ? <span className="badge text-bg-warning">Pendiente de confirmación</span> : <span className="badge text-bg-success">Confirmado</span>}</td>
        {verCostos && <td className="text-end fw-semibold">{pendienteCostos ? '—' : formatoPrecio(ingreso.total)}</td>}
        <td className="text-end text-nowrap">
          {verCostos && pendienteCostos && (
            <button type="button" className="btn btn-sm btn-rancho me-1" onClick={onCostos}>Revisar y confirmar</button>
          )}
          {verCostos && ingreso.facturaPendiente && (
            <button type="button" className="btn btn-sm btn-outline-success me-1" onClick={onFactura}>Factura</button>
          )}
          <button type="button" className="btn btn-sm btn-outline-secondary" onClick={onAlternar} aria-expanded={abierto}>
            {abierto ? 'Ocultar' : 'Detalle'}
          </button>
        </td>
      </tr>
      {abierto && (
        <tr>
          <td colSpan={verCostos ? 7 : 6} className="bg-light">
            <table className="table table-sm mb-1">
              <thead>
                <tr>
                  <th>Producto</th>
                  <th>Empaque</th>
                  <th className="text-end">Cantidad</th>
                  {verCostos && !pendienteCostos && (
                    <>
                      <th className="text-end">Mercadería</th>
                      <th className="text-end">Flete</th>
                      <th className="text-end">Comprador</th>
                      <th className="text-end">Costo unitario</th>
                    </>
                  )}
                </tr>
              </thead>
              <tbody>
                {ingreso.lineas.map((l, n) => (
                  <tr key={n}>
                    <td>
                      {l.producto}
                      {l.fueraDeRango && <span className="badge text-bg-warning ms-2" title="Peso fuera del rango, confirmado">Peso confirmado</span>}
                    </td>
                    <td>{l.tipoEmpaque ? `${l.cantidadEmpaques} × ${l.tipoEmpaque}${l.precioPorEmpaque != null ? ` a ${formatoPrecio(l.precioPorEmpaque)}` : ''}` : '—'}</td>
                    <td className="text-end">{formatoCantidad(l.cantidad, l.unidad)}</td>
                    {verCostos && !pendienteCostos && (
                      <>
                        <td className="text-end">{formatoPrecio(l.costoMercaderia)}</td>
                        <td className="text-end">{formatoPrecio(l.costoFlete)}</td>
                        <td className="text-end">{formatoPrecio(l.costoComprador)}</td>
                        <td className="text-end fw-semibold">{formatoPrecio(l.costoUnitario)}</td>
                      </>
                    )}
                  </tr>
                ))}
              </tbody>
            </table>
            {verCostos && !pendienteCostos && ingreso.origen === 'CompraMercado' && <small className="text-secondary">Comprador: {formatoPrecio(ingreso.tarifaComprador)} por bulto. </small>}
            {ingreso.observacion && <small className="text-secondary">Observación: {ingreso.observacion}</small>}
          </td>
        </tr>
      )}
    </>
  );
}

// RN-21: el Administrador revisa lo que cargó el Cajero, corrige si hace falta y confirma.
function ModalCostos({ ingreso, onCerrar, onListo }) {
  // Se precargan los precios que puso el Cajero (por empaque o por unidad).
  const [precios, setPrecios] = useState(() =>
    Object.fromEntries(
      ingreso.lineas.map((l) => {
        const precio = l.tipoEmpaque ? l.precioPorEmpaque : l.costoUnitario;
        return [l.lineaId, precio ? String(precio).replace('.', ',') : ''];
      }),
    ),
  );
  const [tarifa, setTarifa] = useState('');
  const [error, setError] = useState('');
  const [guardando, setGuardando] = useState(false);
  const esMercado = ingreso.origen === 'CompraMercado';

  const guardar = async (e) => {
    e.preventDefault();
    const lineas = [];
    for (const l of ingreso.lineas) {
      const precio = leerImporte(precios[l.lineaId] ?? '');
      if (!(precio > 0)) return setError(`${l.producto}: ingresá el precio.`);
      lineas.push({ lineaId: l.lineaId, precio });
    }
    const tarifaComprador = esMercado && tarifa.trim() ? leerImporte(tarifa) : 0;
    if (Number.isNaN(tarifaComprador) || tarifaComprador < 0) return setError('La tarifa del comprador no es válida.');
    setGuardando(true);
    setError('');
    try {
      await completarCostosIngreso(ingreso.id, { tarifaComprador, lineas });
      onListo();
    } catch (err) {
      setError(err.message);
      setGuardando(false);
    }
  };

  return (
    <>
      <div className="modal d-block" tabIndex="-1" role="dialog" aria-modal="true">
        <div className="modal-dialog modal-dialog-centered modal-lg">
          <form className="modal-content" onSubmit={guardar} noValidate>
            <div className="modal-header">
              <h2 className="modal-title h5">Revisar y confirmar · {ingreso.proveedor}</h2>
              <button type="button" className="btn-close" aria-label="Cerrar" onClick={onCerrar} />
            </div>
            <div className="modal-body">
              {error && <div className="alert alert-danger py-2">{error}</div>}
              <table className="table align-middle">
                <thead>
                  <tr>
                    <th>Producto</th>
                    <th>Recibido</th>
                    <th style={{ width: 200 }}>Precio</th>
                  </tr>
                </thead>
                <tbody>
                  {ingreso.lineas.map((l) => (
                    <tr key={l.lineaId}>
                      <td>{l.producto}</td>
                      <td>
                        {l.tipoEmpaque ? `${l.cantidadEmpaques} × ${l.tipoEmpaque} · ` : ''}
                        {formatoCantidad(l.cantidad, l.unidad)}
                      </td>
                      <td>
                        <div className="input-group input-group-sm">
                          <span className="input-group-text">$</span>
                          <input
                            inputMode="decimal"
                            className="form-control text-end"
                            value={precios[l.lineaId] ?? ''}
                            onChange={(e) => setPrecios({ ...precios, [l.lineaId]: e.target.value })}
                            aria-label={`Precio de ${l.producto}`}
                          />
                          <span className="input-group-text">{l.tipoEmpaque ? `por ${l.tipoEmpaque.toLowerCase()}` : l.unidad === 'Kg' ? 'por kg' : 'c/u'}</span>
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
              {esMercado && (
                <div className="col-md-5">
                  <label htmlFor="tarifaComp" className="form-label small fw-semibold">Comprador: tarifa por bulto ($)</label>
                  <input id="tarifaComp" inputMode="decimal" className="form-control" placeholder="0" value={tarifa} onChange={(e) => setTarifa(e.target.value)} />
                </div>
              )}
            </div>
            <div className="modal-footer">
              <button type="button" className="btn btn-outline-secondary" onClick={onCerrar}>Cancelar</button>
              <button type="submit" className="btn btn-rancho" disabled={guardando}>{guardando ? 'Confirmando…' : 'Confirmar ingreso'}</button>
            </div>
          </form>
        </div>
      </div>
      <div className="modal-backdrop show" />
    </>
  );
}

// CU-22: cargar o asociar la factura de un ingreso que quedó pendiente.
function ModalFactura({ ingreso, onCerrar, onListo }) {
  const [factura, setFactura] = useState(facturaInicial('nueva'));
  const [facturas, setFacturas] = useState([]);
  const [error, setError] = useState('');
  const [guardando, setGuardando] = useState(false);

  useEffect(() => {
    listarFacturas({ proveedorId: ingreso.proveedorId }).then(setFacturas).catch((e) => setError(e.message));
  }, [ingreso.proveedorId]);

  const guardar = async (e) => {
    e.preventDefault();
    const problema = validarFactura(factura);
    if (problema) return setError(problema);
    setGuardando(true);
    setError('');
    try {
      await aplicarFactura(ingreso, factura, ingreso.total);
      onListo();
    } catch (err) {
      setError(err.message);
      setGuardando(false);
    }
  };

  return (
    <>
      <div className="modal d-block" tabIndex="-1" role="dialog" aria-modal="true">
        <div className="modal-dialog modal-dialog-centered modal-lg">
          <form className="modal-content" onSubmit={guardar} noValidate>
            <div className="modal-header">
              <h2 className="modal-title h5">Factura · {ingreso.proveedor} · {formatoFechaHora(ingreso.fecha)}</h2>
              <button type="button" className="btn-close" aria-label="Cerrar" onClick={onCerrar} />
            </div>
            <div className="modal-body">
              {error && <div className="alert alert-danger py-2">{error}</div>}
              <CamposFactura valor={factura} onCambiar={setFactura} facturas={facturas} totalSugerido={ingreso.total} conDespues={false} />
            </div>
            <div className="modal-footer">
              <button type="button" className="btn btn-outline-secondary" onClick={onCerrar}>Cancelar</button>
              <button type="submit" className="btn btn-rancho" disabled={guardando}>{guardando ? 'Guardando…' : 'Guardar'}</button>
            </div>
          </form>
        </div>
      </div>
      <div className="modal-backdrop show" />
    </>
  );
}
