import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { Link } from 'react-router-dom';
import { useAuth } from '../auth/AuthContext';
import { listarProductos, obtenerProductoPorCodigo } from '../api/catalogo';
import { buscarClientes, cotizarVenta, crearCliente, obtenerCajaActual, obtenerComprobante, registrarVenta } from '../api/ventas';
import ImprimirComprobante from '../componentes/Comprobante';
import { formatoCantidad, formatoPrecio, leerImporte } from '../formato';

// Formas de pago (RF-08). La tecla es el atajo dentro de la ventana de cobro.
const MEDIOS = [
  { valor: 'Efectivo', texto: 'Efectivo', tecla: '1' },
  { valor: 'Debito', texto: 'Débito (POS)', tecla: '2' },
  { valor: 'Transferencia', texto: 'Transferencia', tecla: '3' },
];

// Color de cada categoría en las tarjetas de producto (solo visual).
const COLOR_CATEGORIA = {
  Frutas: '#ef6c00',
  Verduras: '#2e7d32',
  Almacén: '#6d4c41',
  Bebidas: '#1565c0',
  Mascotas: '#6a1b9a',
  Naturales: '#f9a825',
};

// Cantidad escrita a mano: acepta coma o punto decimal ("1,250").
const leerCantidad = (texto) => Number(String(texto).trim().replace(',', '.'));
const redondear = (n) => Math.round(n * 100) / 100;
const textoNumero = (n) => String(n).replace('.', ',');
const esKg = (producto) => producto.unidad === 'Kg';
let siguienteClave = 1;

// Billetes uruguayos con los que el cliente suele pagar: se proponen los montos redondos mayores al total.
function sugerirMontos(total) {
  if (!(total > 0)) return [];
  const candidatos = [50, 100, 500, 1000].map((b) => Math.ceil(total / b) * b).concat([2000]);
  return [...new Set(candidatos)].filter((m) => m > total).sort((a, b) => a - b).slice(0, 4);
}

// Valida una cantidad según la unidad del producto (RN-12). Devuelve el mensaje de error o ''.
function validarCantidad(producto, n) {
  if (!(n > 0)) return 'Ingresá una cantidad mayor que cero.';
  if (!esKg(producto) && !Number.isInteger(n)) return `${producto.nombre} se vende por unidad: la cantidad debe ser entera.`;
  if (esKg(producto) && Math.round(n * 1000) !== n * 1000) return 'Los kg admiten hasta 3 decimales.';
  return '';
}

// CU-07 Registrar venta (mostrador).
// Flujo pensado para el cajero: escanear o tocar el producto, poner el peso si es por kg, y cobrar.
// Atajos: F2 buscar · F4 cobrar · Esc cerrar la ventana abierta.
export default function Venta() {
  const { perfil } = useAuth();
  const [caja, setCaja] = useState(undefined); // undefined: cargando; null: no hay caja abierta
  const [productos, setProductos] = useState([]);
  const [busqueda, setBusqueda] = useState('');
  const [categoria, setCategoria] = useState('Todas');
  const [lineas, setLineas] = useState([]);
  const [pesando, setPesando] = useState(null); // { producto, clave? } — ventana para ingresar o corregir la cantidad
  const [cobrando, setCobrando] = useState(false);
  const [error, setError] = useState('');
  const [ultimaVenta, setUltimaVenta] = useState(null);
  const [comprobante, setComprobante] = useState(null);

  const campoBusqueda = useRef(null);

  const cargarCaja = useCallback(() => obtenerCajaActual().then(setCaja).catch((e) => setError(e.message)), []);
  const cargarProductos = useCallback(
    () =>
      listarProductos({})
        .then((lista) => setProductos(lista.filter((p) => p.activo).sort((a, b) => a.nombre.localeCompare(b.nombre))))
        .catch((e) => setError(e.message)),
    [],
  );

  useEffect(() => {
    cargarCaja();
    cargarProductos();
  }, [cargarCaja, cargarProductos]);

  const enfocarBusqueda = () => setTimeout(() => campoBusqueda.current?.focus(), 0);

  // Atajos de teclado generales.
  useEffect(() => {
    const alPresionar = (e) => {
      if (e.key === 'F2') {
        e.preventDefault();
        campoBusqueda.current?.focus();
      } else if (e.key === 'F4') {
        e.preventDefault();
        if (lineas.length > 0 && !pesando) setCobrando(true);
      } else if (e.key === 'Escape') {
        if (pesando) setPesando(null);
        else if (cobrando) setCobrando(false);
        else setBusqueda('');
        enfocarBusqueda();
      }
    };
    window.addEventListener('keydown', alPresionar);
    return () => window.removeEventListener('keydown', alPresionar);
  }, [lineas.length, pesando, cobrando]);

  const categorias = useMemo(() => ['Todas', ...new Set(productos.map((p) => p.categoria))], [productos]);

  // Productos visibles en la grilla: filtro por categoría y por lo que se escribe (nombre o código).
  const visibles = useMemo(() => {
    const t = busqueda.trim().toLowerCase();
    return productos.filter(
      (p) => (categoria === 'Todas' || p.categoria === categoria) && (!t || p.nombre.toLowerCase().includes(t) || p.codigo.toLowerCase().includes(t)),
    );
  }, [productos, categoria, busqueda]);

  // Cantidad del producto que ya está en la venta (para el aviso de stock, RN-01).
  const enLaVenta = (productoId, sinClave) =>
    lineas.filter((l) => l.producto.id === productoId && l.clave !== sinClave).reduce((t, l) => t + l.cantidad, 0);

  // Agrega o suma una cantidad. Si el producto ya está en la venta, se suma en la misma línea.
  const sumar = (producto, n) => {
    setLineas((actuales) => {
      const existente = actuales.find((l) => l.producto.id === producto.id);
      if (existente) {
        const cantidad = Math.round((existente.cantidad + n) * 1000) / 1000;
        return actuales.map((l) => (l === existente ? { ...l, cantidad, importe: redondear(cantidad * producto.precioVenta) } : l));
      }
      return [...actuales, { clave: siguienteClave++, producto, cantidad: n, importe: redondear(n * producto.precioVenta) }];
    });
    setUltimaVenta(null);
    setError('');
  };

  const reemplazar = (clave, n) =>
    setLineas((actuales) => actuales.map((l) => (l.clave === clave ? { ...l, cantidad: n, importe: redondear(n * l.producto.precioVenta) } : l)));

  const quitar = (clave) => setLineas((actuales) => actuales.filter((l) => l.clave !== clave));

  // Elegir un producto (tocando la tarjeta, la sugerencia o con el lector):
  // por unidad suma 1 al instante; por kg pide el peso de la balanza.
  const elegir = (producto) => {
    setBusqueda('');
    setError('');
    if (esKg(producto)) setPesando({ producto });
    else {
      sumar(producto, 1);
      enfocarBusqueda();
    }
  };

  // Enter en el buscador: el lector de código de barras escribe el código y manda Enter (CP-49).
  const alEnterBusqueda = async (e) => {
    if (e.key !== 'Enter' || !busqueda.trim()) return;
    e.preventDefault();
    const texto = busqueda.trim();
    const exacto = productos.find((p) => p.codigo.toLowerCase() === texto.toLowerCase());
    if (exacto) return elegir(exacto);
    if (visibles.length === 1) return elegir(visibles[0]);
    try {
      elegir(await obtenerProductoPorCodigo(texto));
    } catch (err) {
      setError(err.estado === 404 ? `No hay ningún producto activo con el código o nombre «${texto}».` : err.message); // CP-50
      setBusqueda('');
    }
  };

  const total = redondear(lineas.reduce((t, l) => t + l.importe, 0));
  const articulos = lineas.reduce((t, l) => t + (esKg(l.producto) ? 1 : l.cantidad), 0);

  const cancelarVenta = () => {
    if (lineas.length > 0 && !window.confirm('¿Cancelar la venta en curso? Se quitan todos los productos.')) return;
    setLineas([]);
    setError('');
    enfocarBusqueda();
  };

  // Se ejecuta desde la ventana de cobro.
  const lineasParaApi = () => lineas.map((l) => ({ productoId: l.producto.id, cantidad: l.cantidad }));

  const confirmarCobro = async ({ medio, entregado, cliente, cupon }) => {
    const venta = await registrarVenta({
      lineas: lineasParaApi(),
      clienteId: cliente?.id ?? null,
      medio,
      entregado: medio === 'Efectivo' ? entregado : null,
      cupon: cupon || null,
    });
    // Se pide el comprobante a la API para imprimir los datos tal como quedaron guardados.
    setComprobante(await obtenerComprobante(venta.numero));
    setUltimaVenta({
      numero: venta.numero,
      total: venta.total,
      vuelto: venta.vuelto ?? null,
      paraRevision: venta.paraRevision,
    });
    setLineas([]);
    setCobrando(false);
    cargarCaja();
    cargarProductos(); // el stock cambió
    enfocarBusqueda();
  };

  if (caja === undefined) return <p className="text-secondary">Cargando…</p>;

  if (caja === null)
    return (
      <div className="tarjeta p-4 text-center">
        <h1 className="h4 fw-bold">No hay una caja abierta</h1>
        <p className="text-secondary">Para vender hay que abrir la caja con el efectivo inicial (RN-07).</p>
        <Link to="/caja" className="btn btn-rancho btn-lg">Abrir la caja</Link>
      </div>
    );

  return (
    <div className="pos">
      <div className="d-flex flex-wrap align-items-center gap-2 mb-3">
        <h1 className="h4 fw-bold mb-0 me-auto">Nueva venta</h1>
        <span className="badge text-bg-light border">Caja abierta · {perfil.nombreCompleto}</span>
        <span className="badge text-bg-light border">{caja.cantidadVentas} ventas · efectivo en caja {formatoPrecio(caja.efectivoEsperado)}</span>
        <span className="small text-secondary d-none d-xl-inline">
          <kbd>F2</kbd> buscar · <kbd>F4</kbd> cobrar · <kbd>Esc</kbd> cerrar
        </span>
      </div>

      {ultimaVenta && (
        <div className="alert alert-success d-flex flex-wrap align-items-center gap-3 py-2">
          <span className="fw-semibold">Venta N.º {ultimaVenta.numero} registrada · {formatoPrecio(ultimaVenta.total)}</span>
          {ultimaVenta.vuelto != null && <span className="fs-5 fw-bold">Vuelto: {formatoPrecio(ultimaVenta.vuelto)}</span>}
          {ultimaVenta.paraRevision && <span className="badge text-bg-warning">Quedó para revisión de stock</span>}
          <button type="button" className="btn btn-sm btn-outline-success ms-auto" onClick={() => obtenerComprobante(ultimaVenta.numero).then(setComprobante)}>
            Reimprimir
          </button>
        </div>
      )}
      {error && <div className="alert alert-danger py-2">{error}</div>}

      <div className="row g-3">
        {/* ---------- Izquierda: búsqueda y productos ---------- */}
        <div className="col-lg-7 col-xl-8">
          <div className="tarjeta p-3">
            <input
              ref={campoBusqueda}
              className="form-control form-control-lg mb-3"
              placeholder="Escaneá el código o escribí el nombre (F2)"
              aria-label="Buscar producto"
              autoFocus
              autoComplete="off"
              value={busqueda}
              onChange={(e) => setBusqueda(e.target.value)}
              onKeyDown={alEnterBusqueda}
            />

            <div className="d-flex flex-wrap gap-2 mb-3">
              {categorias.map((c) => (
                <button
                  key={c}
                  type="button"
                  className={`btn btn-sm rounded-pill ${categoria === c ? 'btn-rancho' : 'btn-outline-secondary'}`}
                  onClick={() => {
                    setCategoria(c);
                    enfocarBusqueda();
                  }}
                >
                  {c}
                </button>
              ))}
            </div>

            <div className="pos-grilla">
              {visibles.length === 0 && <p className="text-secondary text-center py-4 mb-0">No hay productos que coincidan.</p>}
              {visibles.map((p) => {
                const sinStock = p.stockActual - enLaVenta(p.id) <= 0;
                return (
                  <button
                    key={p.id}
                    type="button"
                    className="pos-producto"
                    style={{ borderTopColor: COLOR_CATEGORIA[p.categoria] ?? '#90a4ae' }}
                    onClick={() => elegir(p)}
                    title={`Código ${p.codigo}`}
                  >
                    <span className="nombre">{p.nombre}</span>
                    <span className="precio">
                      {formatoPrecio(p.precioVenta)}
                      <small>{esKg(p) ? ' /kg' : ' c/u'}</small>
                    </span>
                    {sinStock ? (
                      <span className="badge text-bg-warning">Sin stock</span>
                    ) : (
                      p.bajoMinimo && <span className="badge text-bg-light border">Stock bajo</span>
                    )}
                  </button>
                );
              })}
            </div>
          </div>
        </div>

        {/* ---------- Derecha: la venta en curso ---------- */}
        <div className="col-lg-5 col-xl-4">
          <div className="tarjeta p-0 pos-ticket">
            <div className="px-3 pt-3 pb-2 d-flex align-items-center border-bottom">
              <span className="fw-bold me-auto">Venta en curso</span>
              <span className="small text-secondary">{articulos} {articulos === 1 ? 'artículo' : 'artículos'}</span>
            </div>

            <div className="pos-lineas">
              {lineas.length === 0 && (
                <p className="text-secondary text-center py-5 mb-0 px-3">Escaneá un producto o tocá una tarjeta para empezar.</p>
              )}
              {lineas.map((l) => {
                const faltaStock = l.cantidad + enLaVenta(l.producto.id, l.clave) > l.producto.stockActual;
                return (
                  <div key={l.clave} className="pos-linea">
                    <div className="d-flex align-items-start">
                      <div className="me-auto">
                        <div className="fw-semibold">{l.producto.nombre}</div>
                        <div className="small text-secondary">
                          {formatoPrecio(l.producto.precioVenta)}
                          {esKg(l.producto) ? ' por kg' : ' c/u'}
                          {faltaStock && <span className="badge text-bg-warning ms-2">Stock insuficiente</span>}
                        </div>
                      </div>
                      <div className="fw-bold text-end">{formatoPrecio(l.importe)}</div>
                    </div>
                    <div className="d-flex align-items-center gap-2 mt-1">
                      {esKg(l.producto) ? (
                        <button type="button" className="btn btn-sm btn-outline-secondary" onClick={() => setPesando({ producto: l.producto, clave: l.clave, actual: l.cantidad })}>
                          {formatoCantidad(l.cantidad, l.producto.unidad)} · cambiar peso
                        </button>
                      ) : (
                        <div className="btn-group btn-group-sm" role="group" aria-label={`Cantidad de ${l.producto.nombre}`}>
                          <button type="button" className="btn btn-outline-secondary" aria-label="Uno menos" onClick={() => (l.cantidad > 1 ? reemplazar(l.clave, l.cantidad - 1) : quitar(l.clave))}>
                            −
                          </button>
                          <button type="button" className="btn btn-outline-secondary px-3" onClick={() => setPesando({ producto: l.producto, clave: l.clave, actual: l.cantidad })}>
                            {l.cantidad}
                          </button>
                          <button type="button" className="btn btn-outline-secondary" aria-label="Uno más" onClick={() => reemplazar(l.clave, l.cantidad + 1)}>
                            +
                          </button>
                        </div>
                      )}
                      <button type="button" className="btn btn-sm btn-outline-danger ms-auto" onClick={() => quitar(l.clave)}>
                        Quitar
                      </button>
                    </div>
                  </div>
                );
              })}
            </div>

            <div className="p-3 border-top">
              <div className="d-flex align-items-end mb-3">
                <span className="text-secondary me-auto">TOTAL</span>
                <span className="venta-total">{formatoPrecio(total)}</span>
              </div>
              <div className="d-grid gap-2">
                <button type="button" className="btn btn-rancho btn-lg py-3 fs-4" onClick={() => setCobrando(true)} disabled={lineas.length === 0}>
                  Cobrar <small className="fs-6 opacity-75">(F4)</small>
                </button>
                <button type="button" className="btn btn-outline-secondary" onClick={cancelarVenta} disabled={lineas.length === 0}>
                  Cancelar venta
                </button>
              </div>
            </div>
          </div>
        </div>
      </div>

      {pesando && (
        <VentanaCantidad
          datos={pesando}
          yaEnLaVenta={enLaVenta(pesando.producto.id, pesando.clave)}
          onCancelar={() => {
            setPesando(null);
            enfocarBusqueda();
          }}
          onAceptar={(n) => {
            if (pesando.clave) reemplazar(pesando.clave, n);
            else sumar(pesando.producto, n);
            setPesando(null);
            enfocarBusqueda();
          }}
        />
      )}

      {cobrando && <VentanaCobro subtotal={total} lineas={lineasParaApi()} onCancelar={() => setCobrando(false)} onConfirmar={confirmarCobro} />}

      {comprobante && <ImprimirComprobante comprobante={comprobante} onImpreso={() => setComprobante(null)} />}
    </div>
  );
}

// Ventana superpuesta simple (sin el JavaScript de Bootstrap).
function Ventana({ titulo, children, onCerrar, ancho = '' }) {
  return (
    <>
      <div className="modal d-block" tabIndex="-1" role="dialog" aria-modal="true" aria-label={titulo}>
        <div className={`modal-dialog modal-dialog-centered ${ancho}`}>
          <div className="modal-content">
            <div className="modal-header">
              <h2 className="modal-title h5 fw-bold">{titulo}</h2>
              <button type="button" className="btn-close" aria-label="Cerrar" onClick={onCerrar} />
            </div>
            {children}
          </div>
        </div>
      </div>
      <div className="modal-backdrop show" />
    </>
  );
}

// Cantidad o peso de un producto, con teclado numérico en pantalla para usar con el dedo.
function VentanaCantidad({ datos, yaEnLaVenta, onCancelar, onAceptar }) {
  const { producto, actual } = datos;
  const [texto, setTexto] = useState(actual != null ? textoNumero(actual) : '');
  const [error, setError] = useState('');
  const campo = useRef(null);

  useEffect(() => {
    campo.current?.focus();
    campo.current?.select();
  }, []);

  const n = leerCantidad(texto);
  const importe = n > 0 ? redondear(n * producto.precioVenta) : 0;
  const faltaStock = n > 0 && yaEnLaVenta + n > producto.stockActual;

  const tecla = (t) => {
    setError('');
    if (t === '⌫') return setTexto((v) => v.slice(0, -1));
    if (t === ',' && (texto.includes(',') || !esKg(producto))) return;
    setTexto((v) => v + t);
    campo.current?.focus();
  };

  const aceptar = (e) => {
    e.preventDefault();
    const mensaje = validarCantidad(producto, n);
    if (mensaje) return setError(mensaje);
    onAceptar(n);
  };

  return (
    <Ventana titulo={producto.nombre} onCerrar={onCancelar} ancho="modal-sm">
      <form onSubmit={aceptar} noValidate>
        <div className="modal-body">
          <div className="small text-secondary mb-2">
            {formatoPrecio(producto.precioVenta)} {esKg(producto) ? 'por kg' : 'c/u'} · stock {formatoCantidad(producto.stockActual, producto.unidad)}
          </div>
          <label htmlFor="cantidad" className="form-label fw-semibold">
            {esKg(producto) ? 'Peso de la balanza (kg)' : 'Cantidad'}
          </label>
          <input
            id="cantidad"
            ref={campo}
            inputMode="decimal"
            autoComplete="off"
            className="form-control form-control-lg text-end fs-3"
            value={texto}
            onChange={(e) => {
              setTexto(e.target.value);
              setError('');
            }}
          />
          <div className="pos-teclado mt-2">
            {['7', '8', '9', '4', '5', '6', '1', '2', '3', ',', '0', '⌫'].map((t) => (
              <button key={t} type="button" className="btn btn-light border" onClick={() => tecla(t)} disabled={t === ',' && !esKg(producto)}>
                {t}
              </button>
            ))}
          </div>
          <div className="d-flex justify-content-between mt-3">
            <span className="text-secondary">Importe</span>
            <span className="fs-4 fw-bold">{formatoPrecio(importe)}</span>
          </div>
          {faltaStock && <div className="alert alert-warning py-1 small mt-2 mb-0">El stock registrado no alcanza: la venta quedará para revisión (RN-01).</div>}
          {error && <div className="alert alert-danger py-1 small mt-2 mb-0">{error}</div>}
        </div>
        <div className="modal-footer">
          <button type="button" className="btn btn-outline-secondary" onClick={onCancelar}>
            Cancelar
          </button>
          <button type="submit" className="btn btn-rancho px-4">
            {actual != null ? 'Guardar' : 'Agregar'} (Enter)
          </button>
        </div>
      </form>
    </Ventana>
  );
}

// Cobro: forma de pago, lo que entrega el cliente, vuelto, cliente opcional, cupón y descuentos (RN-22).
function VentanaCobro({ subtotal, lineas, onCancelar, onConfirmar }) {
  const [medio, setMedio] = useState('Efectivo');
  const [entregado, setEntregado] = useState('');
  const [cliente, setCliente] = useState(null);
  const [verCliente, setVerCliente] = useState(false);
  const [error, setError] = useState('');
  const [guardando, setGuardando] = useState(false);
  const [textoCupon, setTextoCupon] = useState('');
  const [cupon, setCupon] = useState('');
  const [cotizacion, setCotizacion] = useState(null);
  const campoEntregado = useRef(null);

  // Cada vez que cambia el cliente o el cupón, se recalculan los descuentos en el servidor.
  const lineasJson = JSON.stringify(lineas);
  useEffect(() => {
    let vigente = true;
    cotizarVenta({ lineas: JSON.parse(lineasJson), clienteId: cliente?.id ?? null, cupon: cupon || null })
      .then((c) => vigente && setCotizacion(c))
      .catch((e) => vigente && setError(e.message));
    return () => {
      vigente = false;
    };
  }, [lineasJson, cliente, cupon]);

  // Total a cobrar con descuentos; mientras se calcula, el subtotal.
  const total = cotizacion?.total ?? subtotal;
  const lineasConDescuento = cotizacion?.lineas.filter((l) => l.descuento > 0) ?? [];
  const botonConfirmar = useRef(null);

  // Con efectivo se escribe lo que entrega; con débito o transferencia, Enter confirma directo.
  useEffect(() => {
    if (medio === 'Efectivo') campoEntregado.current?.focus();
    else botonConfirmar.current?.focus();
  }, [medio]);

  // Si no se escribe nada, se toma que paga justo.
  const recibido = entregado === '' ? total : leerImporte(entregado);
  const vuelto = !Number.isNaN(recibido) && recibido >= total ? redondear(recibido - total) : null;

  const confirmar = async (e) => {
    e?.preventDefault();
    if (guardando) return;
    if (medio === 'Efectivo' && (Number.isNaN(recibido) || recibido < total)) return setError('Lo entregado es menor que el total.'); // CP-72
    setGuardando(true);
    setError('');
    try {
      await onConfirmar({ medio, entregado: recibido, cliente, cupon: cotizacion?.cuponAplicado ? cupon : null });
    } catch (err) {
      setError(err.message);
      setGuardando(false);
    }
  };

  // Atajos 1, 2 y 3 para la forma de pago (cuando no se está escribiendo en un campo).
  const alPresionar = (e) => {
    if (e.target.tagName === 'INPUT') return;
    const m = MEDIOS.find((x) => x.tecla === e.key);
    if (m) setMedio(m.valor);
  };

  return (
    <Ventana titulo="Cobrar" onCerrar={onCancelar}>
      <form onSubmit={confirmar} onKeyDown={alPresionar} noValidate>
        <div className="modal-body">
          <div className="text-center mb-3">
            <div className="text-secondary small">TOTAL A COBRAR</div>
            <div className="venta-total">{formatoPrecio(total)}</div>
            {cotizacion?.descuentos > 0 && (
              <div className="small text-success fw-semibold">
                Subtotal {formatoPrecio(cotizacion.subtotal)} · ahorra {formatoPrecio(cotizacion.descuentos)}
              </div>
            )}
          </div>

          {lineasConDescuento.length > 0 && (
            <ul className="list-unstyled small border rounded p-2 mb-3">
              {lineasConDescuento.map((l, i) => (
                <li key={i} className="d-flex">
                  <span className="me-auto">
                    {l.producto}: {l.descuentoNombre} ({Number(l.porcentaje)} %)
                  </span>
                  <span className="text-success">−{formatoPrecio(l.descuento)}</span>
                </li>
              ))}
            </ul>
          )}

          <div className="row g-2 mb-3">
            {MEDIOS.map((m) => (
              <div className="col-4" key={m.valor}>
                <button type="button" className={`btn w-100 py-3 ${medio === m.valor ? 'btn-rancho' : 'btn-outline-secondary'}`} onClick={() => setMedio(m.valor)}>
                  {m.texto}
                  <div className="small opacity-75">tecla {m.tecla}</div>
                </button>
              </div>
            ))}
          </div>

          {medio === 'Efectivo' && (
            <div className="tarjeta mb-3">
              <label htmlFor="entregado" className="form-label fw-semibold">¿Con cuánto paga?</label>
              <input
                id="entregado"
                ref={campoEntregado}
                inputMode="decimal"
                autoComplete="off"
                className="form-control form-control-lg text-end fs-4"
                placeholder={`${textoNumero(total)} (justo)`}
                value={entregado}
                onChange={(e) => {
                  setEntregado(e.target.value);
                  setError('');
                }}
              />
              <div className="d-flex flex-wrap gap-2 mt-2">
                <button type="button" className="btn btn-outline-secondary btn-sm" onClick={() => setEntregado('')}>
                  Justo
                </button>
                {sugerirMontos(total).map((m) => (
                  <button key={m} type="button" className="btn btn-outline-secondary btn-sm" onClick={() => setEntregado(String(m))}>
                    {formatoPrecio(m)}
                  </button>
                ))}
              </div>
              <div className="d-flex justify-content-between align-items-end mt-3">
                <span className="text-secondary">Vuelto</span>
                <span className="pos-vuelto">{vuelto == null ? '—' : formatoPrecio(vuelto)}</span>
              </div>
            </div>
          )}
          {medio === 'Debito' && <p className="text-secondary">Pasá la tarjeta por el POS y confirmá cuando el pago esté aprobado.</p>}
          {medio === 'Transferencia' && <p className="text-secondary">Confirmá cuando veas la transferencia acreditada.</p>}

          {cliente ? (
            <div className="d-flex align-items-center border rounded p-2">
              <div className="me-auto small">
                Cliente: <span className="fw-semibold">{cliente.nombre} {cliente.apellido}</span> · CI {cliente.cedula}
                {cliente.convenio && <span className="badge text-bg-success ms-2">Convenio {cliente.convenio}</span>}
              </div>
              <button type="button" className="btn btn-sm btn-outline-secondary" onClick={() => setCliente(null)}>
                Quitar
              </button>
            </div>
          ) : verCliente ? (
            <SelectorCliente
              onElegir={(c) => {
                setCliente(c);
                setVerCliente(false);
              }}
              onCerrar={() => setVerCliente(false)}
            />
          ) : (
            <button type="button" className="btn btn-sm btn-outline-secondary" onClick={() => setVerCliente(true)}>
              + Asociar cliente (opcional; si no, consumidor final)
            </button>
          )}

          <div className="input-group input-group-sm mt-3" onKeyDown={(e) => e.key === 'Enter' && (e.preventDefault(), setCupon(textoCupon.trim()))}>
            <input className="form-control" placeholder="Código de cupón (opcional)" value={textoCupon} onChange={(e) => setTextoCupon(e.target.value.toUpperCase())} aria-label="Cupón" />
            <button type="button" className="btn btn-outline-secondary" onClick={() => setCupon(textoCupon.trim())} disabled={!textoCupon.trim()}>
              Aplicar
            </button>
            {cupon && (
              <button type="button" className="btn btn-outline-secondary" onClick={() => { setCupon(''); setTextoCupon(''); }}>
                Quitar
              </button>
            )}
          </div>
          {cotizacion?.avisoCupon && <div className="small text-warning-emphasis mt-1">{cotizacion.avisoCupon}</div>}
          {cotizacion?.cuponAplicado && <div className="small text-success mt-1">Cupón {cupon} aplicado.</div>}

          {error && <div className="alert alert-danger py-2 mt-3 mb-0">{error}</div>}
        </div>
        <div className="modal-footer">
          <button type="button" className="btn btn-outline-secondary" onClick={onCancelar} disabled={guardando}>
            Volver
          </button>
          <button type="submit" ref={botonConfirmar} className="btn btn-rancho btn-lg px-4" disabled={guardando}>
            {guardando ? 'Registrando…' : 'Confirmar e imprimir (Enter)'}
          </button>
        </div>
      </form>
    </Ventana>
  );
}

// Cliente opcional: búsqueda por cédula o nombre, o alta rápida (RN-10, CP-73, CP-77).
function SelectorCliente({ onElegir, onCerrar }) {
  const [texto, setTexto] = useState('');
  const [resultados, setResultados] = useState([]);
  const [nuevo, setNuevo] = useState(null);
  const [error, setError] = useState('');

  useEffect(() => {
    if (texto.trim().length < 2) {
      setResultados([]);
      return undefined;
    }
    const espera = setTimeout(() => buscarClientes(texto).then(setResultados).catch((e) => setError(e.message)), 300);
    return () => clearTimeout(espera);
  }, [texto]);

  // Va dentro del formulario de cobro: se guarda con un botón, no con submit, para no cobrar sin querer.
  const guardarNuevo = async () => {
    try {
      onElegir(await crearCliente({ ...nuevo, telefono: nuevo.telefono.trim() || null }));
    } catch (err) {
      setError(err.message);
    }
  };

  const sinEnter = (e) => {
    if (e.key === 'Enter') e.preventDefault();
  };

  return (
    <div className="border rounded p-2">
      <div className="d-flex align-items-center mb-2">
        <span className="small fw-semibold me-auto">{nuevo ? 'Cliente nuevo' : 'Buscar cliente'}</span>
        <button type="button" className="btn-close btn-sm" aria-label="Cerrar" onClick={onCerrar} />
      </div>
      {error && <div className="alert alert-danger py-1 small">{error}</div>}
      {nuevo ? (
        <div className="row g-2" onKeyDown={sinEnter}>
          <div className="col-12">
            <input className="form-control form-control-sm" placeholder="Cédula (1.234.567-2)" value={nuevo.cedula} onChange={(e) => setNuevo({ ...nuevo, cedula: e.target.value })} aria-label="Cédula" />
          </div>
          <div className="col-6">
            <input className="form-control form-control-sm" placeholder="Nombre" value={nuevo.nombre} onChange={(e) => setNuevo({ ...nuevo, nombre: e.target.value })} aria-label="Nombre" />
          </div>
          <div className="col-6">
            <input className="form-control form-control-sm" placeholder="Apellido" value={nuevo.apellido} onChange={(e) => setNuevo({ ...nuevo, apellido: e.target.value })} aria-label="Apellido" />
          </div>
          <div className="col-12">
            <input className="form-control form-control-sm" placeholder="Teléfono (opcional)" value={nuevo.telefono} onChange={(e) => setNuevo({ ...nuevo, telefono: e.target.value })} aria-label="Teléfono" />
          </div>
          <div className="col-12 text-end">
            <button type="button" className="btn btn-sm btn-outline-secondary me-2" onClick={() => setNuevo(null)}>
              Volver a buscar
            </button>
            <button type="button" className="btn btn-sm btn-rancho" onClick={guardarNuevo}>
              Guardar cliente
            </button>
          </div>
        </div>
      ) : (
        <>
          <input
            className="form-control form-control-sm mb-2"
            placeholder="Cédula o nombre…"
            aria-label="Buscar cliente por cédula o nombre"
            value={texto}
            onChange={(e) => setTexto(e.target.value)}
            onKeyDown={sinEnter}
            autoComplete="off"
            autoFocus
          />
          {resultados.map((c) => (
            <button key={c.id} type="button" className="btn btn-sm btn-light w-100 text-start mb-1" onClick={() => onElegir(c)}>
              {c.apellido}, {c.nombre} <small className="text-secondary">CI {c.cedula}</small>
            </button>
          ))}
          <button type="button" className="btn btn-sm btn-outline-secondary mt-2" onClick={() => setNuevo({ cedula: texto.replace(/[^\d.-]/g, ''), nombre: '', apellido: '', telefono: '' })}>
            + Cliente nuevo
          </button>
        </>
      )}
    </div>
  );
}
