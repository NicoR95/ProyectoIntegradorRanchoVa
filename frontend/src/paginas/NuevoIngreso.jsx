import { useEffect, useMemo, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { useAuth } from '../auth/AuthContext';
import Buscador from '../componentes/Buscador';
import { CamposFactura, aplicarFactura, facturaInicial, validarFactura } from '../componentes/FacturaIngreso';
import { listarProductos } from '../api/catalogo';
import { listarEmpaques, listarRangos } from '../api/empaques';
import { listarFacturas } from '../api/facturas';
import { registrarIngreso } from '../api/ingresos';
import { listarProveedores } from '../api/proveedores';
import { ahoraLocal, calcularLineaIngreso, calcularMargen, formatoCantidad, formatoMargen, formatoPrecio, leerImporte } from '../formato';

let siguienteClave = 1;
const lineaVacia = (productoId = '', tipoEmpaqueId = '') => ({
  clave: siguienteClave++,
  productoId: String(productoId),
  porEmpaque: Boolean(tipoEmpaqueId),
  tipoEmpaqueId: String(tipoEmpaqueId),
  cantidadEmpaques: '',
  precioPorEmpaque: '',
  cantidad: '',
  cantidadEditada: false, // si el usuario escribió los kg, ya no se recalculan con el promedio del rango
  costoUnitario: '',
  pesoConfirmado: false,
});

// Cantidades: acepta coma o punto decimal ("230,5").
const leerCantidad = (texto) => (String(texto).trim() === '' ? NaN : Number(String(texto).trim().replace(',', '.')));

// CU-05 Registrar ingreso de mercadería.
// El Cajero registra lo que llegó con sus cantidades y precios; queda pendiente hasta que el Administrador
// lo revisa y lo confirma (RN-21). El Administrador puede registrar todo de una vez, factura incluida.
export default function NuevoIngreso() {
  const navegar = useNavigate();
  const { esAdministrador } = useAuth();
  const [proveedores, setProveedores] = useState([]);
  const [productos, setProductos] = useState([]);
  const [empaques, setEmpaques] = useState([]);
  const [rangos, setRangos] = useState([]);
  const [facturas, setFacturas] = useState([]);
  const [cabecera, setCabecera] = useState({
    proveedorId: '',
    origen: 'CompraMercado',
    fecha: ahoraLocal(),
    tarifaComprador: '',
    observacion: '',
  });
  const [lineas, setLineas] = useState([]);
  const [factura, setFactura] = useState(facturaInicial('nueva'));
  const [error, setError] = useState('');
  const [guardando, setGuardando] = useState(false);

  useEffect(() => {
    Promise.all([listarProveedores({}), listarProductos({}), listarEmpaques({}), listarRangos()])
      .then(([pr, pd, em, ra]) => {
        setProveedores(pr);
        setProductos(pd.filter((p) => p.activo).sort((a, b) => a.nombre.localeCompare(b.nombre)));
        setEmpaques(em);
        setRangos(ra);
      })
      .catch((e) => setError(e.message));
  }, []);

  // Facturas del proveedor elegido, para asociarlas al ingreso (CU-22).
  useEffect(() => {
    setFacturas([]);
    if (!cabecera.proveedorId || !esAdministrador) return;
    listarFacturas({ proveedorId: cabecera.proveedorId })
      .then(setFacturas)
      .catch((e) => setError(e.message));
  }, [cabecera.proveedorId, esAdministrador]);

  // Al elegir un producto se agrega una línea. Si tiene un rango de peso definido, se propone ese empaque.
  const agregarProducto = (producto) => {
    setError('');
    const existente = lineas.find((l) => Number(l.productoId) === producto.id);
    if (existente) {
      setTimeout(() => document.getElementById(`ce${existente.clave}`)?.focus() ?? document.getElementById(`cd${existente.clave}`)?.focus(), 0);
      return;
    }
    const rango = rangos.find((r) => r.productoId === producto.id);
    const nueva = lineaVacia(producto.id, rango ? rango.tipoEmpaqueId : '');
    setLineas((actuales) => [...actuales, nueva]);
    setTimeout(() => document.getElementById(nueva.porEmpaque ? `ce${nueva.clave}` : `cd${nueva.clave}`)?.focus(), 0);
  };

  const proveedorElegido = proveedores.find((p) => p.id === Number(cabecera.proveedorId));

  const esMercado = cabecera.origen === 'CompraMercado';
  const tarifaComprador = esMercado ? leerImporte(cabecera.tarifaComprador || '0') || 0 : 0;

  const productoDe = (id) => productos.find((p) => p.id === Number(id));
  const empaqueDe = (id) => empaques.find((t) => t.id === Number(id));
  const rangoDe = (productoId, tipoId) => rangos.find((r) => r.productoId === Number(productoId) && r.tipoEmpaqueId === Number(tipoId));

  // Recalcula cada línea: costo con logística (RN-14), peso por empaque contra el rango (RN-15) y margen nuevo (RN-03).
  const calculadas = useMemo(
    () =>
      lineas.map((l) => {
        const producto = productoDe(l.productoId);
        const empaque = empaqueDe(l.tipoEmpaqueId);
        const rango = producto?.unidad === 'Kg' && l.porEmpaque ? rangoDe(l.productoId, l.tipoEmpaqueId) : null;
        const cantidadEmpaques = Number(l.cantidadEmpaques);
        const cantidad = leerCantidad(l.cantidad);
        const calculo = calcularLineaIngreso({
          porEmpaque: l.porEmpaque,
          esMercado,
          empaque,
          tarifaComprador,
          cantidadEmpaques,
          precioPorEmpaque: leerImporte(l.precioPorEmpaque),
          cantidad,
          costoUnitario: leerImporte(l.costoUnitario),
        });
        const pesoPorEmpaque = rango && cantidadEmpaques > 0 && cantidad > 0 ? cantidad / cantidadEmpaques : null;
        const fueraDeRango = pesoPorEmpaque != null && (pesoPorEmpaque < rango.pesoMinimo || pesoPorEmpaque > rango.pesoMaximo);
        return { ...l, producto, empaque, rango, calculo, pesoPorEmpaque, fueraDeRango, margen: calcularMargen(producto?.precioVenta, calculo?.costoUnitario) };
      }),
    // eslint-disable-next-line react-hooks/exhaustive-deps
    [lineas, productos, empaques, rangos, esMercado, tarifaComprador],
  );

  const cambiarLinea = (clave, cambios) =>
    setLineas((actuales) =>
      actuales.map((l) => {
        if (l.clave !== clave) return l;
        const nueva = { ...l, ...cambios };
        // Propone los kg con el promedio del rango mientras el usuario no los haya escrito (empaques sin pesar).
        const producto = productoDe(nueva.productoId);
        const rango = producto?.unidad === 'Kg' && nueva.porEmpaque ? rangoDe(nueva.productoId, nueva.tipoEmpaqueId) : null;
        if (rango && !nueva.cantidadEditada && Number(nueva.cantidadEmpaques) > 0) {
          nueva.cantidad = String(Math.round(Number(nueva.cantidadEmpaques) * rango.pesoPromedio * 1000) / 1000).replace('.', ',');
        }
        if ('cantidad' in cambios || 'cantidadEmpaques' in cambios) nueva.pesoConfirmado = false;
        return nueva;
      }),
    );

  const total = calculadas.reduce((t, l) => t + (l.calculo?.total ?? 0), 0);
  const logistica = calculadas.reduce((t, l) => t + (l.calculo ? l.calculo.flete + l.calculo.comprador : 0), 0);

  const validar = () => {
    if (!cabecera.proveedorId) return 'Elegí el proveedor.';
    if (!cabecera.fecha) return 'Ingresá la fecha y hora del ingreso.';
    if (calculadas.length === 0) return 'Agregá al menos un producto.';
    for (const l of calculadas) {
      const n = l.producto?.nombre ?? 'Producto';
      if (l.porEmpaque && !l.empaque) return `${n}: elegí el empaque.`;
      if (l.porEmpaque && !(Number.isInteger(Number(l.cantidadEmpaques)) && Number(l.cantidadEmpaques) > 0)) return `${n}: la cantidad de empaques debe ser un número entero.`;
      if (!(leerCantidad(l.cantidad) > 0)) return `${n}: ingresá la cantidad recibida.`;
      if (!l.calculo) return `${n}: completá el precio.`;
      if (l.producto.unidad === 'Unidad' && !Number.isInteger(leerCantidad(l.cantidad))) return `${n}: ${l.producto.nombre} se vende por unidad; la cantidad debe ser entera.`; // CP-30
      if (l.fueraDeRango && !l.pesoConfirmado) return `${n}: el peso por empaque está fuera del rango. Revisalo o confirmalo.`; // CP-62
    }
    return esAdministrador ? validarFactura(factura) : null;
  };

  const confirmar = async () => {
    const problema = validar();
    if (problema) return setError(problema);
    setError('');
    setGuardando(true);
    try {
      const ingreso = await registrarIngreso({
        proveedorId: Number(cabecera.proveedorId),
        origen: cabecera.origen,
        fecha: cabecera.fecha,
        facturaProveedorId: null,
        sinFactura: false,
        tarifaComprador: esAdministrador ? tarifaComprador : 0,
        observacion: cabecera.observacion.trim() || null,
        lineas: calculadas.map((l) => ({
          productoId: l.producto.id,
          tipoEmpaqueId: l.porEmpaque ? l.empaque.id : null,
          cantidadEmpaques: l.porEmpaque ? Number(l.cantidadEmpaques) : null,
          precioPorEmpaque: l.porEmpaque ? leerImporte(l.precioPorEmpaque) : null,
          cantidad: leerCantidad(l.cantidad),
          costoUnitario: !l.porEmpaque ? leerImporte(l.costoUnitario) : null,
          pesoConfirmado: l.pesoConfirmado,
        })),
      });
      // La factura se aplica después de registrar el ingreso: si falla (por ejemplo, número repetido),
      // el ingreso ya quedó guardado y la factura se puede cargar desde la lista.
      let avisoFactura = null;
      if (esAdministrador) {
        try {
          await aplicarFactura(ingreso, factura, Math.round(total * 100) / 100);
        } catch (e) {
          avisoFactura = `El ingreso quedó registrado, pero la factura no se pudo cargar: ${e.message} Cargala desde la lista.`;
        }
      }
      navegar('/ingresos', { state: { registrado: ingreso.id, pendienteCostos: !esAdministrador, avisoFactura } });
    } catch (e) {
      setError(e.message);
    } finally {
      setGuardando(false);
    }
  };

  const cambiarCabecera = (campo) => (e) => setCabecera({ ...cabecera, [campo]: e.target.value });

  return (
    <>
      <div className="d-flex align-items-center mb-3">
        <h1 className="h4 fw-bold mb-0 me-auto">Nuevo ingreso de mercadería</h1>
        <Link to="/ingresos" className="btn btn-outline-secondary">Volver</Link>
      </div>

      <div className="tarjeta p-3 mb-3">
        <div className="row g-3">
          <div className="col-md-4">
            <label htmlFor="proveedor" className="form-label small fw-semibold">Proveedor (en el mercado, el puesto)</label>
            {proveedorElegido ? (
              <div className="input-group">
                <span className="form-control bg-light">{proveedorElegido.nombre}</span>
                <button type="button" className="btn btn-outline-secondary" onClick={() => { setCabecera({ ...cabecera, proveedorId: '' }); setFactura(facturaInicial('nueva')); }}>
                  Cambiar
                </button>
              </div>
            ) : (
              <Buscador
                id="proveedor"
                items={proveedores}
                textoDe={(p) => p.nombre}
                detalleDe={(p) => (p.tipoDocumento === 'Cedula' ? 'Productor' : '')}
                codigoDe={(p) => p.documento}
                onElegir={(p) => setCabecera({ ...cabecera, proveedorId: String(p.id) })}
                placeholder="Escribí el nombre del proveedor…"
                autoFocus
              />
            )}
          </div>
          <div className="col-md-4">
            <span className="form-label small fw-semibold d-block">Origen</span>
            <div className="btn-group w-100" role="group" aria-label="Origen del ingreso">
              {[
                ['CompraMercado', 'Compra en el mercado'],
                ['EntregaProveedor', 'Entrega del proveedor'],
              ].map(([valor, texto]) => (
                <button key={valor} type="button" className={`btn ${cabecera.origen === valor ? 'btn-rancho' : 'btn-outline-secondary'}`} onClick={() => setCabecera({ ...cabecera, origen: valor })}>
                  {texto}
                </button>
              ))}
            </div>
          </div>
          <div className="col-md-4">
            <label htmlFor="fecha" className="form-label small fw-semibold">Fecha y hora</label>
            <input id="fecha" type="datetime-local" className="form-control" value={cabecera.fecha} onChange={cambiarCabecera('fecha')} />
          </div>
          {esAdministrador && esMercado && (
            <div className="col-md-4">
              <label htmlFor="comprador" className="form-label small fw-semibold">Comprador: tarifa por bulto ($)</label>
              <input id="comprador" inputMode="decimal" className="form-control" placeholder="0" value={cabecera.tarifaComprador} onChange={cambiarCabecera('tarifaComprador')} />
              <div className="form-text">Solo se cobra en los empaques que cuentan como bulto (cajones y bolsas grandes).</div>
            </div>
          )}
          <div className={esAdministrador && esMercado ? 'col-md-8' : 'col-md-12'}>
            <label htmlFor="observacion" className="form-label small fw-semibold">Observación (opcional)</label>
            <input id="observacion" className="form-control" value={cabecera.observacion} onChange={cambiarCabecera('observacion')} />
          </div>
        </div>
      </div>

      {!esAdministrador && (
        <div className="alert alert-info py-2">Registrá lo que llegó con su cantidad y su precio (por empaque o por unidad). El administrador lo revisa y lo confirma.</div>
      )}

      <div className="tarjeta p-3 mb-3">
        <label htmlFor="buscarProducto" className="form-label small fw-semibold">Agregar producto</label>
        <Buscador
          id="buscarProducto"
          items={productos}
          textoDe={(p) => p.nombre}
          codigoDe={(p) => p.codigo}
          detalleDe={(p) => `${p.codigo} · stock ${formatoCantidad(p.stockActual, p.unidad)}`}
          onElegir={agregarProducto}
          placeholder="Escribí las primeras letras o escaneá el código de barras"
          tamano="form-control-lg"
        />
      </div>

      {calculadas.length === 0 && <p className="text-secondary text-center py-3">Todavía no agregaste productos.</p>}

      {calculadas.map((l) => (
        <div key={l.clave} className="tarjeta p-3 mb-2">
          <div className="row g-2 align-items-end">
            <div className="col-md-4">
              <div className="fw-semibold">{l.producto?.nombre}</div>
              <div className="small text-secondary">{l.producto?.codigo} · se vende por {l.producto?.unidad === 'Kg' ? 'kg' : 'unidad'}</div>
            </div>
            <div className="col-md-3">
              <div className="btn-group btn-group-sm w-100" role="group" aria-label="Tipo de línea">
                <button type="button" className={`btn ${l.porEmpaque ? 'btn-rancho' : 'btn-outline-secondary'}`} onClick={() => cambiarLinea(l.clave, { porEmpaque: true })}>Por empaque</button>
                <button type="button" className={`btn ${!l.porEmpaque ? 'btn-rancho' : 'btn-outline-secondary'}`} onClick={() => cambiarLinea(l.clave, { porEmpaque: false })}>Directa</button>
              </div>
            </div>
            <div className="col-md-5 text-end">
              <button type="button" className="btn btn-sm btn-outline-danger" onClick={() => setLineas(lineas.filter((x) => x.clave !== l.clave))}>Quitar</button>
            </div>

            {l.porEmpaque ? (
              <>
                <div className="col-6 col-md-3">
                  <label className="form-label small mb-1" htmlFor={`emp${l.clave}`}>Empaque</label>
                  <select id={`emp${l.clave}`} className="form-select" value={l.tipoEmpaqueId} onChange={(e) => cambiarLinea(l.clave, { tipoEmpaqueId: e.target.value, cantidadEditada: false })}>
                    <option value="">Elegí…</option>
                    {empaques.map((t) => (
                      <option key={t.id} value={t.id}>{t.nombre}</option>
                    ))}
                  </select>
                </div>
                <div className="col-6 col-md-2">
                  <label className="form-label small mb-1" htmlFor={`ce${l.clave}`}>Cantidad</label>
                  <input id={`ce${l.clave}`} inputMode="numeric" className="form-control" value={l.cantidadEmpaques} onChange={(e) => cambiarLinea(l.clave, { cantidadEmpaques: e.target.value })} />
                </div>
                <div className="col-6 col-md-3">
                  <label className="form-label small mb-1" htmlFor={`pe${l.clave}`}>Precio por empaque ($)</label>
                  <input id={`pe${l.clave}`} inputMode="decimal" className="form-control" value={l.precioPorEmpaque} onChange={(e) => cambiarLinea(l.clave, { precioPorEmpaque: e.target.value })} />
                </div>
                <div className="col-6 col-md-4">
                  <label className="form-label small mb-1" htmlFor={`kg${l.clave}`}>
                    {l.producto?.unidad === 'Unidad' ? 'Unidades recibidas' : 'Kg recibidos'}
                    {l.rango && <span className="text-secondary"> (rango {l.rango.pesoMinimo}–{l.rango.pesoMaximo} kg)</span>}
                  </label>
                  <input id={`kg${l.clave}`} inputMode="decimal" className="form-control" value={l.cantidad} onChange={(e) => cambiarLinea(l.clave, { cantidad: e.target.value, cantidadEditada: true })} />
                </div>
              </>
            ) : (
              <>
                <div className="col-6 col-md-3">
                  <label className="form-label small mb-1" htmlFor={`cd${l.clave}`}>{l.producto?.unidad === 'Unidad' ? 'Unidades' : 'Kg'}</label>
                  <input id={`cd${l.clave}`} inputMode="decimal" className="form-control" value={l.cantidad} onChange={(e) => cambiarLinea(l.clave, { cantidad: e.target.value })} />
                </div>
                <div className="col-6 col-md-3">
                  <label className="form-label small mb-1" htmlFor={`cu${l.clave}`}>Precio por {l.producto?.unidad === 'Kg' ? 'kg' : 'unidad'} ($)</label>
                  <input id={`cu${l.clave}`} inputMode="decimal" className="form-control" value={l.costoUnitario} onChange={(e) => cambiarLinea(l.clave, { costoUnitario: e.target.value })} />
                </div>
              </>
            )}
          </div>

          {l.fueraDeRango && (
            <div className="alert alert-warning py-2 mt-2 mb-0 d-flex align-items-center gap-3">
              <span className="me-auto">
                {l.pesoPorEmpaque.toFixed(3).replace('.', ',')} kg por {l.empaque.nombre.toLowerCase()}: fuera del rango ({l.rango.pesoMinimo} a {l.rango.pesoMaximo} kg).
              </span>
              <div className="form-check mb-0">
                <input id={`conf${l.clave}`} type="checkbox" className="form-check-input" checked={l.pesoConfirmado} onChange={(e) => cambiarLinea(l.clave, { pesoConfirmado: e.target.checked })} />
                <label htmlFor={`conf${l.clave}`} className="form-check-label">Confirmo el peso</label>
              </div>
            </div>
          )}

          {!esAdministrador && l.calculo && (
            <div className="small text-secondary mt-2">
              Importe de la línea: <strong className="text-body">{formatoPrecio(l.calculo.mercaderia)}</strong>
            </div>
          )}
          {esAdministrador && l.calculo && (
            <div className="small text-secondary mt-2">
              Mercadería {formatoPrecio(l.calculo.mercaderia)}
              {l.porEmpaque && esMercado && <> · Flete {formatoPrecio(l.calculo.flete)} · Comprador {formatoPrecio(l.calculo.comprador)}</>}
              {' · '}
              <strong className="text-body">Costo {formatoPrecio(l.calculo.costoUnitario)} por {l.producto?.unidad === 'Kg' ? 'kg' : 'unidad'}</strong>
              {' · '}Precio de venta {formatoPrecio(l.producto?.precioVenta)} · Margen nuevo{' '}
              <span className={l.margen != null && l.margen < 0 ? 'text-danger fw-semibold' : ''}>{formatoMargen(l.margen)}</span>
              {l.margen != null && l.margen < 0 && ' (revisá el precio)'}
            </div>
          )}
        </div>
      ))}

      {esAdministrador && cabecera.proveedorId && (
        <div className="tarjeta p-3 mb-3">
          <div className="fw-semibold mb-2">Factura</div>
          <CamposFactura valor={factura} onCambiar={setFactura} facturas={facturas} totalSugerido={Math.round(total * 100) / 100} />
        </div>
      )}

      {error && <div className="alert alert-danger">{error}</div>}

      <div className="tarjeta p-3 d-flex flex-wrap align-items-center gap-3">
        <div className="me-auto">
          {esAdministrador ? (
            <>
              Mercadería {formatoPrecio(total - logistica)} · Logística {formatoPrecio(logistica)} · <strong>Total {formatoPrecio(total)}</strong>
            </>
          ) : (
            <>
              {calculadas.length} productos · <strong>Total {formatoPrecio(calculadas.reduce((t, l) => t + (l.calculo?.mercaderia ?? 0), 0))}</strong>
            </>
          )}
        </div>
        <button type="button" className="btn btn-rancho" onClick={confirmar} disabled={guardando}>
          {guardando ? 'Registrando…' : 'Confirmar ingreso'}
        </button>
      </div>
    </>
  );
}
