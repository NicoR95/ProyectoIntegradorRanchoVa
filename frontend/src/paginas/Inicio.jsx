import { useCallback, useEffect, useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import { useAuth } from '../auth/AuthContext';
import Avisos from '../componentes/Avisos';
import { listarProductos } from '../api/catalogo';
import { listarFacturas } from '../api/facturas';
import { listarIngresos } from '../api/ingresos';
import { listarVentas, obtenerCajaActual } from '../api/ventas';
import { formatoCantidad, formatoFecha, formatoMargen, formatoPrecio } from '../formato';
import { ResumenAlertas } from './AlertasStock';

// ---------- Fechas (todo en hora local del comercio) ----------
const DIA = 24 * 60 * 60 * 1000;
const aISO = (d) => `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
const diaDe = (fecha) => aISO(new Date(fecha));
const sumarDias = (d, n) => new Date(d.getFullYear(), d.getMonth(), d.getDate() + n);
const NOMBRE_DIA = ['dom', 'lun', 'mar', 'mié', 'jue', 'vie', 'sáb'];
const MEDIOS = { Efectivo: 'Efectivo', Debito: 'Débito (POS)', Transferencia: 'Transferencia' };
const suma = (lista, f) => lista.reduce((t, x) => t + f(x), 0);

// Variación porcentual contra el período anterior (null si no hay base para comparar).
const variacion = (actual, anterior) => (anterior > 0 ? Math.round(((actual - anterior) / anterior) * 100) : null);

// Panel general según el rol. El Administrador ve un tablero con pestañas; el cajero, sus accesos.
export default function Inicio() {
  const { esAdministrador, perfil } = useAuth();
  return esAdministrador ? <PanelAdministrador nombre={perfil.nombreCompleto} /> : <PanelCajero nombre={perfil.nombreCompleto} />;
}

// ======================================================================
// Cajero
// ======================================================================
function PanelCajero({ nombre }) {
  const [caja, setCaja] = useState(undefined);
  useEffect(() => {
    obtenerCajaActual().then(setCaja).catch(() => setCaja(null));
  }, []);

  const accesos = [
    { ruta: '/venta', titulo: 'Nueva venta', detalle: caja ? 'La caja está abierta' : 'Primero abrí la caja', principal: true },
    { ruta: '/caja', titulo: caja ? 'Cerrar caja' : 'Abrir caja', detalle: caja ? `Efectivo en caja ${formatoPrecio(caja.efectivoEsperado)}` : 'Con el efectivo inicial' },
    { ruta: '/ventas', titulo: 'Ventas', detalle: 'Ver y reimprimir comprobantes' },
    { ruta: '/ingresos/nuevo', titulo: 'Recibir mercadería', detalle: 'Lo que llegó del mercado o del proveedor' },
    { ruta: '/mermas', titulo: 'Registrar merma', detalle: 'Lo que se tiró en el turno de reposición' },
    { ruta: '/lista-precios', titulo: 'Lista de precios', detalle: 'Imprimir los precios vigentes' },
  ];

  return (
    <>
      <h1 className="h4 fw-bold mb-1">Hola, {nombre.split(' ')[0]}</h1>
      <p className="text-secondary mb-4">{caja ? `Caja abierta · ${caja.cantidadVentas} ventas hoy` : caja === null ? 'No hay una caja abierta.' : ''}</p>
      <div className="mb-3">
        <ResumenAlertas />
      </div>
      <div className="row g-3">
        {accesos.map((a) => (
          <div className="col-sm-6 col-xl-4" key={a.ruta}>
            <Link to={a.ruta} className={`tarjeta acceso d-block text-center py-4 text-decoration-none ${a.principal ? 'principal' : ''}`}>
              <div className="h5 fw-bold mb-1">{a.titulo}</div>
              <div className="small">{a.detalle}</div>
            </Link>
          </div>
        ))}
      </div>
      <div className="mt-4">
        <Avisos puedeGestionar={false} />
      </div>
    </>
  );
}

// ======================================================================
// Administrador
// ======================================================================
const PESTANAS = [
  ['resumen', 'Resumen'],
  ['ventas', 'Ventas'],
  ['productos', 'Productos'],
  ['pagos', 'Pagos a proveedores'],
];

function PanelAdministrador({ nombre }) {
  const [pestana, setPestana] = useState('resumen');
  const [datos, setDatos] = useState(null);
  const [error, setError] = useState('');
  const [actualizado, setActualizado] = useState(null);

  const cargar = useCallback(async () => {
    const hoy = new Date();
    // Ventas desde el inicio del mes anterior (para comparar meses) y, como mínimo, de los últimos 30 días.
    const inicioMesAnterior = new Date(hoy.getFullYear(), hoy.getMonth() - 1, 1);
    const desde = aISO(new Date(Math.min(inicioMesAnterior, sumarDias(hoy, -30))));
    const inicioMes = aISO(new Date(hoy.getFullYear(), hoy.getMonth(), 1));
    try {
      const [productos, ventas, facturas, ingresos, caja] = await Promise.all([
        listarProductos({}),
        listarVentas({ desde }),
        listarFacturas({}),
        listarIngresos({ desde: inicioMes }),
        obtenerCajaActual(),
      ]);
      setDatos({ productos: productos.filter((p) => p.activo), ventas: ventas.filter((v) => v.estado !== 'Anulada'), facturas, ingresos, caja });
      setActualizado(new Date());
      setError('');
    } catch (e) {
      setError(e.message);
    }
  }, []);

  useEffect(() => {
    cargar();
  }, [cargar]);

  const calculos = useMemo(() => (datos ? calcular(datos) : null), [datos]);

  return (
    <>
      <div className="d-flex flex-wrap align-items-center gap-2 mb-3">
        <div className="me-auto">
          <h1 className="h4 fw-bold mb-0">Hola, {nombre.split(' ')[0]}</h1>
          <div className="small text-secondary text-capitalize">
            {new Date().toLocaleDateString('es-UY', { weekday: 'long', day: 'numeric', month: 'long' })}
          </div>
        </div>
        {actualizado && <span className="small text-secondary">Actualizado {actualizado.toLocaleTimeString('es-UY', { hour: '2-digit', minute: '2-digit' })}</span>}
        <button type="button" className="btn btn-sm btn-outline-secondary" onClick={cargar}>
          Actualizar
        </button>
      </div>

      <ul className="nav nav-tabs mb-3">
        {PESTANAS.map(([clave, texto]) => (
          <li className="nav-item" key={clave}>
            <button type="button" className={`nav-link ${pestana === clave ? 'active fw-semibold' : ''}`} onClick={() => setPestana(clave)}>
              {texto}
              {clave === 'pagos' && calculos?.facturasVencidas.length > 0 && <span className="badge text-bg-danger ms-2">{calculos.facturasVencidas.length}</span>}
              {clave === 'productos' && calculos?.reponer.length > 0 && <span className="badge text-bg-warning ms-2">{calculos.reponer.length}</span>}
            </button>
          </li>
        ))}
      </ul>

      {error && <div className="alert alert-danger">{error}</div>}
      {!calculos && !error && <p className="text-secondary">Cargando el tablero…</p>}

      {calculos && pestana === 'resumen' && <Resumen c={calculos} caja={datos.caja} irA={setPestana} />}
      {calculos && pestana === 'ventas' && <Ventas c={calculos} />}
      {calculos && pestana === 'productos' && <Productos c={calculos} />}
      {calculos && pestana === 'pagos' && <Pagos c={calculos} />}
    </>
  );
}

// Todos los indicadores se calculan acá, a partir de los datos de la API.
function calcular({ productos, ventas, facturas, ingresos }) {
  const ahora = new Date();
  const hoy = aISO(ahora);
  const mismoDiaSemanaPasada = aISO(sumarDias(ahora, -7));
  const dia = ahora.getDate();
  const mesActual = (v) => {
    const f = new Date(v.fecha);
    return f.getFullYear() === ahora.getFullYear() && f.getMonth() === ahora.getMonth();
  };
  // Mes anterior hasta el mismo día del mes, para comparar períodos iguales.
  const mesAnteriorAlDia = (v) => {
    const f = new Date(v.fecha);
    const ref = new Date(ahora.getFullYear(), ahora.getMonth() - 1, 1);
    return f.getFullYear() === ref.getFullYear() && f.getMonth() === ref.getMonth() && f.getDate() <= dia;
  };

  const ventasHoy = ventas.filter((v) => diaDe(v.fecha) === hoy);
  const ventasSemanaPasada = ventas.filter((v) => diaDe(v.fecha) === mismoDiaSemanaPasada);
  const ventasMes = ventas.filter(mesActual);
  const ventasMesAnterior = ventas.filter(mesAnteriorAlDia);
  const desde30 = aISO(sumarDias(ahora, -29));
  const ventas30 = ventas.filter((v) => diaDe(v.fecha) >= desde30);

  const totalHoy = suma(ventasHoy, (v) => v.total);
  const totalMes = suma(ventasMes, (v) => v.total);
  const totalMesAnterior = suma(ventasMesAnterior, (v) => v.total);

  // Últimos 14 días, día por día.
  const porDia = Array.from({ length: 14 }, (_, i) => {
    const d = sumarDias(ahora, i - 13);
    const clave = aISO(d);
    const delDia = ventas.filter((v) => diaDe(v.fecha) === clave);
    return { clave, etiqueta: `${NOMBRE_DIA[d.getDay()]} ${d.getDate()}`, total: suma(delDia, (v) => v.total), cantidad: delDia.length };
  });

  // Ventas por hora (últimos 30 días): sirve para organizar turnos y reposición.
  const porHora = Array.from({ length: 24 }, (_, h) => ({ hora: h, total: 0, cantidad: 0 }));
  ventas30.forEach((v) => {
    const h = new Date(v.fecha).getHours();
    porHora[h].total += v.total;
    porHora[h].cantidad += 1;
  });
  const horasConVentas = porHora.filter((h) => h.cantidad > 0);
  const horas = horasConVentas.length ? porHora.slice(horasConVentas[0].hora, horasConVentas[horasConVentas.length - 1].hora + 1) : [];

  // Promedio por día de la semana (últimos 30 días).
  const porDiaSemana = NOMBRE_DIA.map((nombre, i) => {
    const dias = new Set(ventas30.filter((v) => new Date(v.fecha).getDay() === i).map((v) => diaDe(v.fecha)));
    const total = suma(ventas30.filter((v) => new Date(v.fecha).getDay() === i), (v) => v.total);
    return { nombre, promedio: dias.size ? total / dias.size : 0 };
  });

  const medios = Object.keys(MEDIOS).map((m) => ({ medio: m, total: suma(ventasMes.filter((v) => v.medio === m), (v) => v.total) }));

  // Productos más vendidos del mes, con margen bruto estimado según el costo de referencia actual (RN-02).
  const costoPorCodigo = Object.fromEntries(productos.map((p) => [p.codigo, p.costoReferencia]));
  const acumulado = {};
  ventasMes.forEach((v) =>
    v.lineas.forEach((l) => {
      const a = (acumulado[l.codigo] ??= { codigo: l.codigo, producto: l.producto, unidad: l.unidad, cantidad: 0, importe: 0, costo: 0, conCosto: true });
      a.cantidad += l.cantidad;
      a.importe += l.importe - (l.descuento ?? 0); // neto de descuentos (RN-22)
      const costo = costoPorCodigo[l.codigo];
      if (costo == null) a.conCosto = false;
      else a.costo += costo * l.cantidad;
    }),
  );
  const ranking = Object.values(acumulado).sort((a, b) => b.importe - a.importe);
  const margenMes = suma(ranking.filter((r) => r.conCosto), (r) => r.importe - r.costo);
  const importeConCosto = suma(ranking.filter((r) => r.conCosto), (r) => r.importe);

  // Productos.
  const vendidos30 = new Set(ventas30.flatMap((v) => v.lineas.map((l) => l.codigo)));
  const sinStock = productos.filter((p) => p.stockActual <= 0);
  const reponer = productos
    .filter((p) => p.bajoMinimo || p.stockActual <= 0)
    .map((p) => ({ ...p, falta: Math.max(p.stockMinimo - p.stockActual, 0) }))
    .sort((a, b) => a.stockActual - a.stockMinimo - (b.stockActual - b.stockMinimo));
  const sinCosto = productos.filter((p) => p.costoReferencia == null);
  const margenBajo = productos.filter((p) => p.margen != null && p.margen < 20).sort((a, b) => a.margen - b.margen);
  const sinMovimiento = productos.filter((p) => p.stockActual > 0 && !vendidos30.has(p.codigo));
  const valorStock = suma(productos.filter((p) => p.stockActual > 0 && p.costoReferencia != null), (p) => p.stockActual * p.costoReferencia);
  const categorias = [...new Set(productos.map((p) => p.categoria))].map((nombre) => {
    const delaCat = productos.filter((p) => p.categoria === nombre);
    return {
      nombre,
      cantidad: delaCat.length,
      reponer: delaCat.filter((p) => p.bajoMinimo || p.stockActual <= 0).length,
      ventasMes: suma(ranking.filter((r) => delaCat.some((p) => p.codigo === r.codigo)), (r) => r.importe),
    };
  });

  // Pagos a proveedores (RN-18).
  const pendientes = facturas.filter((f) => f.estado !== 'Pagada').sort((a, b) => (a.vencimiento ?? '9999').localeCompare(b.vencimiento ?? '9999'));
  const limite7 = aISO(sumarDias(ahora, 7));
  const facturasVencidas = pendientes.filter((f) => f.vencida);
  const facturasProximas = pendientes.filter((f) => !f.vencida && f.vencimiento && f.vencimiento <= limite7);
  const pagadoMes = suma(facturas.flatMap((f) => f.pagos).filter(mesActual), (p) => p.importe);

  return {
    hoy: { total: totalHoy, cantidad: ventasHoy.length, variacion: variacion(totalHoy, suma(ventasSemanaPasada, (v) => v.total)) },
    mes: {
      total: totalMes,
      cantidad: ventasMes.length,
      ticket: ventasMes.length ? totalMes / ventasMes.length : 0,
      variacion: variacion(totalMes, totalMesAnterior),
      margen: importeConCosto > 0 ? { importe: margenMes, porcentaje: (margenMes / importeConCosto) * 100 } : null,
      proyeccion: dia > 0 ? (totalMes / dia) * new Date(ahora.getFullYear(), ahora.getMonth() + 1, 0).getDate() : 0,
    },
    porDia,
    horas,
    porDiaSemana,
    medios,
    ranking,
    paraRevision: ventas30.filter((v) => v.paraRevision),
    productos,
    sinStock,
    reponer,
    sinCosto,
    margenBajo,
    sinMovimiento,
    valorStock,
    categorias,
    pendientes,
    facturasVencidas,
    facturasProximas,
    deudaTotal: suma(pendientes, (f) => f.saldo),
    pagadoMes,
    comprasMes: suma(ingresos, (i) => i.total),
  };
}

// ---------- Piezas visuales ----------
// Tarjeta de indicador: valor, detalle y (si hay) la comparación en su propia línea, como etiqueta.
function Indicador({ titulo, valor, detalle, cambio, comparacion, tono, enlace }) {
  return (
    <div className="tarjeta indicador h-100">
      <div className="text-secondary small">{titulo}</div>
      <div className={`dato ${tono ?? ''}`}>{valor}</div>
      {detalle && <div className="small text-secondary">{detalle}</div>}
      {comparacion && (
        <div className="comparativa">
          {cambio != null ? (
            <span className={`etiqueta-cambio ${cambio > 0 ? 'sube' : cambio < 0 ? 'baja' : ''}`}>
              {cambio > 0 ? '▲' : cambio < 0 ? '▼' : '='} {Math.abs(cambio)} %
            </span>
          ) : (
            <span className="etiqueta-cambio">sin datos</span>
          )}
          <span>{comparacion}</span>
        </div>
      )}
      {enlace && <div className="mt-auto pt-2">{enlace}</div>}
    </div>
  );
}

const diaDeHoy = () => new Date().toLocaleDateString('es-UY', { weekday: 'long' });
const unaOVarias = (n, singular, plural) => `${n} ${n === 1 ? singular : plural}`;

// Montos cortos para las barras: 850, 12k, 1,2M.
const compacto = (v) => (v <= 0 ? '' : v < 1000 ? String(Math.round(v)) : v < 1e6 ? `${Math.round(v / 1000)}k` : `${(v / 1e6).toFixed(1).replace('.', ',')}M`);

// Gráfico de barras verticales simple, sin librerías.
function Barras({ datos, valor, etiqueta, titulo, resaltarUltima }) {
  const max = Math.max(...datos.map(valor), 1);
  return (
    <div className="grafico-barras" role="img" aria-label={titulo}>
      {datos.map((d, i) => (
        <div className="columna" key={etiqueta(d)} title={`${etiqueta(d)}: ${formatoPrecio(valor(d))}`}>
          <div className="valor">{compacto(valor(d))}</div>
          <div className="zona">
            <div className={`barra ${resaltarUltima && i === datos.length - 1 ? 'actual' : ''}`} style={{ height: `${(valor(d) / max) * 100}%` }} />
          </div>
          <div className="etiqueta">{etiqueta(d)}</div>
        </div>
      ))}
    </div>
  );
}

// Barra horizontal con porcentaje.
function Proporcion({ texto, valor, total }) {
  const pct = total > 0 ? (valor / total) * 100 : 0;
  return (
    <div className="mb-2">
      <div className="d-flex small">
        <span className="me-auto">{texto}</span>
        <span className="fw-semibold">{formatoPrecio(valor)}</span>
        <span className="text-secondary ms-2" style={{ width: 42, textAlign: 'right' }}>{Math.round(pct)} %</span>
      </div>
      <div className="progress" style={{ height: 8 }}>
        <div className="progress-bar bg-success" style={{ width: `${pct}%` }} />
      </div>
    </div>
  );
}

const Vacio = ({ children }) => <p className="text-secondary small mb-0">{children}</p>;

// ======================================================================
// Pestaña Resumen
// ======================================================================
function Resumen({ c, caja, irA }) {
  // Lo que requiere atención hoy, de lo más urgente a lo menos.
  const atencion = [
    ...c.facturasVencidas.map((f) => ({ tono: 'danger', texto: `Factura ${f.numero} de ${f.proveedor} vencida (${formatoFecha(f.vencimiento)}) · saldo ${formatoPrecio(f.saldo)}`, ir: 'pagos' })),
    ...c.facturasProximas.map((f) => ({ tono: 'warning', texto: `Vence ${formatoFecha(f.vencimiento)}: factura ${f.numero} de ${f.proveedor} · ${formatoPrecio(f.saldo)}`, ir: 'pagos' })),
    ...(c.sinStock.length ? [{ tono: 'warning', texto: `${c.sinStock.length} productos sin stock`, ir: 'productos' }] : []),
    ...(c.reponer.length - c.sinStock.length > 0 ? [{ tono: 'info', texto: `${c.reponer.length - c.sinStock.length} productos por debajo del mínimo`, ir: 'productos' }] : []),
    ...(c.paraRevision.length ? [{ tono: 'info', texto: `${c.paraRevision.length} ventas de los últimos 30 días quedaron para revisión de stock (RN-01)`, ruta: '/ventas' }] : []),
    ...(c.sinCosto.length ? [{ tono: 'secondary', texto: `${c.sinCosto.length} productos todavía sin costo: no se puede calcular su margen`, ir: 'productos' }] : []),
  ];

  return (
    <>
      <div className="mb-3">
        <ResumenAlertas />
      </div>
      <div className="row g-3 mb-3">
        <div className="col-sm-6 col-xl-3">
          <Indicador titulo="Ventas de hoy" valor={formatoPrecio(c.hoy.total)} cambio={c.hoy.variacion} detalle={unaOVarias(c.hoy.cantidad, 'venta', 'ventas')} comparacion={`respecto al ${diaDeHoy()} pasado`} />
        </div>
        <div className="col-sm-6 col-xl-3">
          <Indicador titulo="Ventas del mes" valor={formatoPrecio(c.mes.total)} cambio={c.mes.variacion} detalle={unaOVarias(c.mes.cantidad, 'venta', 'ventas')} comparacion="respecto al mes anterior a esta fecha" />
        </div>
        <div className="col-sm-6 col-xl-3">
          <Indicador
            titulo="Caja"
            valor={caja ? 'Abierta' : 'Cerrada'}
            tono={caja ? 'text-success' : 'text-secondary'}
            detalle={caja ? `Efectivo en caja ${formatoPrecio(caja.efectivoEsperado)}` : 'Hay que abrirla para vender'}
            enlace={<Link to="/caja" className="btn btn-sm btn-outline-secondary">Ir a Caja</Link>}
          />
        </div>
        <div className="col-sm-6 col-xl-3">
          <Indicador
            titulo="Deuda con proveedores"
            valor={formatoPrecio(c.deudaTotal)}
            tono={c.facturasVencidas.length ? 'text-danger' : ''}
            detalle={`${c.pendientes.length} facturas pendientes${c.facturasVencidas.length ? ` · ${c.facturasVencidas.length} vencidas` : ''}`}
          />
        </div>
      </div>

      <div className="row g-3">
        <div className="col-xl-8">
          <div className="tarjeta mb-3">
            <div className="d-flex align-items-center mb-2">
              <h2 className="h6 fw-bold mb-0 me-auto">Ventas de los últimos 14 días</h2>
              <button type="button" className="btn btn-sm btn-outline-secondary" onClick={() => irA('ventas')}>Ver estadísticas</button>
            </div>
            <Barras datos={c.porDia} valor={(d) => d.total} etiqueta={(d) => d.etiqueta} titulo="Ventas por día" resaltarUltima />
          </div>

          <div className="tarjeta">
            <h2 className="h6 fw-bold mb-3">Requiere atención</h2>
            {atencion.length === 0 ? (
              <Vacio>Todo en orden: no hay vencimientos, faltantes ni ventas para revisar.</Vacio>
            ) : (
              <ul className="list-unstyled mb-0">
                {atencion.map((a, i) => (
                  <li key={i} className="d-flex align-items-center gap-2 py-2 border-bottom">
                    <span className={`punto bg-${a.tono}`} />
                    <span className="me-auto">{a.texto}</span>
                    {a.ir ? (
                      <button type="button" className="btn btn-sm btn-outline-secondary" onClick={() => irA(a.ir)}>Ver</button>
                    ) : (
                      <Link to={a.ruta} className="btn btn-sm btn-outline-secondary">Ver</Link>
                    )}
                  </li>
                ))}
              </ul>
            )}
          </div>
        </div>

        <div className="col-xl-4">
          <div className="tarjeta mb-3">
            <h2 className="h6 fw-bold mb-3">Accesos rápidos</h2>
            <div className="d-grid gap-2">
              <Link to="/venta" className="btn btn-rancho">Nueva venta</Link>
              <Link to="/ingresos/nuevo" className="btn btn-outline-secondary">Registrar ingreso de mercadería</Link>
              <Link to="/mermas" className="btn btn-outline-secondary">Registrar merma</Link>
              <Link to="/facturas" className="btn btn-outline-secondary">Cargar o pagar una factura</Link>
              <Link to="/productos" className="btn btn-outline-secondary">Productos y precios</Link>
            </div>
          </div>
          <div className="mb-3">
            <Avisos puedeGestionar titulo="Avisos al equipo" />
          </div>
          <Recordatorios />
        </div>
      </div>
    </>
  );
}

// ---------- Recordatorios y tareas propias ----------
// Se guardan en este navegador (localStorage). Más adelante pueden pasar a la base de datos.
const CLAVE_RECORDATORIOS = 'ranchova.recordatorios';
function leerRecordatorios() {
  try {
    return JSON.parse(localStorage.getItem(CLAVE_RECORDATORIOS)) ?? [];
  } catch {
    return [];
  }
}

function Recordatorios() {
  const [lista, setLista] = useState(leerRecordatorios);
  const [texto, setTexto] = useState('');
  const [fecha, setFecha] = useState('');
  const hoy = aISO(new Date());

  const guardar = (nueva) => {
    setLista(nueva);
    try {
      localStorage.setItem(CLAVE_RECORDATORIOS, JSON.stringify(nueva));
    } catch {
      /* si el navegador no deja guardar, queda solo en pantalla */
    }
  };

  const agregar = (e) => {
    e.preventDefault();
    if (!texto.trim()) return;
    guardar([...lista, { id: Date.now(), texto: texto.trim(), fecha: fecha || null, hecho: false }]);
    setTexto('');
    setFecha('');
  };

  const ordenada = [...lista].sort((a, b) => a.hecho - b.hecho || (a.fecha ?? '9999').localeCompare(b.fecha ?? '9999'));

  return (
    <div className="tarjeta">
      <h2 className="h6 fw-bold mb-3">Recordatorios y tareas</h2>
      <form className="mb-2" onSubmit={agregar}>
        <input className="form-control form-control-sm mb-2" placeholder="Ej.: pedir bananas, pagar UTE, llamar al contador…" value={texto} onChange={(e) => setTexto(e.target.value)} aria-label="Nuevo recordatorio" />
        <div className="d-flex gap-2">
          <input type="date" className="form-control form-control-sm" value={fecha} onChange={(e) => setFecha(e.target.value)} aria-label="Fecha (opcional)" />
          <button type="submit" className="btn btn-sm btn-rancho">Agregar</button>
        </div>
      </form>
      {ordenada.length === 0 && <Vacio>No hay recordatorios.</Vacio>}
      <ul className="list-unstyled mb-0">
        {ordenada.map((r) => {
          const atrasado = !r.hecho && r.fecha && r.fecha < hoy;
          const esHoy = !r.hecho && r.fecha === hoy;
          return (
            <li key={r.id} className="d-flex align-items-start gap-2 py-1">
              <input
                type="checkbox"
                className="form-check-input mt-1"
                checked={r.hecho}
                onChange={() => guardar(lista.map((x) => (x.id === r.id ? { ...x, hecho: !x.hecho } : x)))}
                aria-label={`Marcar «${r.texto}» como hecho`}
              />
              <span className={`me-auto small ${r.hecho ? 'text-decoration-line-through text-secondary' : ''}`}>
                {r.texto}
                {r.fecha && <span className={`ms-1 badge ${atrasado ? 'text-bg-danger' : esHoy ? 'text-bg-warning' : 'text-bg-light border'}`}>{esHoy ? 'hoy' : formatoFecha(r.fecha)}</span>}
              </span>
              <button type="button" className="btn btn-sm btn-link text-danger p-0" aria-label="Borrar" onClick={() => guardar(lista.filter((x) => x.id !== r.id))}>
                ✕
              </button>
            </li>
          );
        })}
      </ul>
    </div>
  );
}

// ======================================================================
// Pestaña Ventas
// ======================================================================
function Ventas({ c }) {
  const totalMedios = suma(c.medios, (m) => m.total);
  return (
    <>
      <div className="row g-3 mb-3">
        <div className="col-sm-6 col-xl-3">
          <Indicador titulo="Ventas del mes" valor={formatoPrecio(c.mes.total)} cambio={c.mes.variacion} detalle={unaOVarias(c.mes.cantidad, 'venta', 'ventas')} comparacion="respecto al mes anterior a esta fecha" />
        </div>
        <div className="col-sm-6 col-xl-3">
          <Indicador titulo="Ticket promedio" valor={formatoPrecio(c.mes.ticket)} detalle="por venta, en el mes" />
        </div>
        <div className="col-sm-6 col-xl-3">
          <Indicador
            titulo="Margen bruto estimado"
            valor={c.mes.margen ? formatoPrecio(c.mes.margen.importe) : '—'}
            detalle={c.mes.margen ? `${formatoMargen(c.mes.margen.porcentaje)} de lo vendido (costo de referencia actual)` : 'Faltan costos de los productos'}
          />
        </div>
        <div className="col-sm-6 col-xl-3">
          <Indicador titulo="Proyección del mes" valor={formatoPrecio(c.mes.proyeccion)} detalle="si se mantiene el promedio diario" />
        </div>
      </div>

      <div className="row g-3">
        <div className="col-xl-8">
          <div className="tarjeta mb-3">
            <h2 className="h6 fw-bold mb-2">Ventas por día (últimos 14 días)</h2>
            <Barras datos={c.porDia} valor={(d) => d.total} etiqueta={(d) => d.etiqueta} titulo="Ventas por día" resaltarUltima />
          </div>
          <div className="row g-3">
            <div className="col-md-6">
              <div className="tarjeta h-100">
                <h2 className="h6 fw-bold mb-1">Horas de más venta</h2>
                <div className="small text-secondary mb-2">Últimos 30 días. Útil para organizar turnos y reposición.</div>
                {c.horas.length ? <Barras datos={c.horas} valor={(h) => h.total} etiqueta={(h) => `${h.hora}h`} titulo="Ventas por hora" /> : <Vacio>Todavía no hay ventas.</Vacio>}
              </div>
            </div>
            <div className="col-md-6">
              <div className="tarjeta h-100">
                <h2 className="h6 fw-bold mb-1">Promedio por día de la semana</h2>
                <div className="small text-secondary mb-2">Últimos 30 días. Ayuda a planificar las compras.</div>
                <Barras datos={c.porDiaSemana} valor={(d) => d.promedio} etiqueta={(d) => d.nombre} titulo="Promedio por día de la semana" />
              </div>
            </div>
          </div>
        </div>

        <div className="col-xl-4">
          <div className="tarjeta mb-3">
            <h2 className="h6 fw-bold mb-3">Formas de pago del mes</h2>
            {c.medios.map((m) => (
              <Proporcion key={m.medio} texto={MEDIOS[m.medio]} valor={m.total} total={totalMedios} />
            ))}
          </div>
          <div className="tarjeta">
            <h2 className="h6 fw-bold mb-3">Más vendidos del mes</h2>
            {c.ranking.length === 0 ? (
              <Vacio>Todavía no hay ventas este mes.</Vacio>
            ) : (
              <table className="table table-sm mb-0">
                <tbody>
                  {c.ranking.slice(0, 8).map((r, i) => (
                    <tr key={r.codigo}>
                      <td className="text-secondary">{i + 1}</td>
                      <td>
                        {r.producto}
                        <div className="small text-secondary">{formatoCantidad(r.cantidad, r.unidad)}</div>
                      </td>
                      <td className="text-end fw-semibold">{formatoPrecio(r.importe)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            )}
          </div>
        </div>
      </div>
    </>
  );
}

// ======================================================================
// Pestaña Productos
// ======================================================================
const VISTAS_PRODUCTOS = [
  ['reponer', 'Para reponer'],
  ['margen', 'Margen bajo (< 20 %)'],
  ['quietos', 'Sin ventas en 30 días'],
  ['costo', 'Sin costo'],
];

function Productos({ c }) {
  const [vista, setVista] = useState('reponer');
  const listas = { reponer: c.reponer, margen: c.margenBajo, quietos: c.sinMovimiento, costo: c.sinCosto };
  const lista = listas[vista];

  return (
    <>
      <div className="row g-3 mb-3">
        <div className="col-sm-6 col-xl-3">
          <Indicador titulo="Productos activos" valor={c.productos.length} detalle={`en ${c.categorias.length} categorías`} enlace={<Link to="/productos" className="btn btn-sm btn-outline-secondary">Ir al catálogo</Link>} />
        </div>
        <div className="col-sm-6 col-xl-3">
          <Indicador titulo="Para reponer" valor={c.reponer.length} tono={c.reponer.length ? 'text-danger' : ''} detalle={`${c.sinStock.length} sin stock`} />
        </div>
        <div className="col-sm-6 col-xl-3">
          <Indicador titulo="Valor del stock" valor={formatoPrecio(c.valorStock)} detalle="a costo de referencia" />
        </div>
        <div className="col-sm-6 col-xl-3">
          <Indicador titulo="Compras del mes" valor={formatoPrecio(c.comprasMes)} detalle="ingresos de mercadería" enlace={<Link to="/ingresos" className="btn btn-sm btn-outline-secondary">Ver ingresos</Link>} />
        </div>
      </div>

      <div className="row g-3">
        <div className="col-xl-8">
          <div className="tarjeta">
            <div className="d-flex flex-wrap gap-2 mb-3">
              {VISTAS_PRODUCTOS.map(([clave, texto]) => (
                <button key={clave} type="button" className={`btn btn-sm rounded-pill ${vista === clave ? 'btn-rancho' : 'btn-outline-secondary'}`} onClick={() => setVista(clave)}>
                  {texto} <span className="opacity-75">({listas[clave].length})</span>
                </button>
              ))}
            </div>
            {lista.length === 0 ? (
              <Vacio>No hay productos en esta lista.</Vacio>
            ) : (
              <div className="table-responsive">
                <table className="table table-sm align-middle mb-0">
                  <thead>
                    <tr>
                      <th>Producto</th>
                      <th>Categoría</th>
                      <th className="text-end">Stock</th>
                      <th className="text-end">{vista === 'reponer' ? 'Mínimo' : 'Precio'}</th>
                      <th className="text-end">{vista === 'reponer' ? 'Falta' : 'Margen'}</th>
                    </tr>
                  </thead>
                  <tbody>
                    {lista.map((p) => (
                      <tr key={p.id}>
                        <td>{p.nombre}</td>
                        <td className="text-secondary">{p.categoria}</td>
                        <td className={`text-end ${p.stockActual <= 0 ? 'text-danger fw-semibold' : ''}`}>{formatoCantidad(p.stockActual, p.unidad)}</td>
                        {vista === 'reponer' ? (
                          <>
                            <td className="text-end">{formatoCantidad(p.stockMinimo, p.unidad)}</td>
                            <td className="text-end fw-semibold">{formatoCantidad(p.falta, p.unidad)}</td>
                          </>
                        ) : (
                          <>
                            <td className="text-end">{formatoPrecio(p.precioVenta)}</td>
                            <td className="text-end">{formatoMargen(p.margen)}</td>
                          </>
                        )}
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
            {vista === 'reponer' && c.reponer.length > 0 && (
              <Link to="/ingresos/nuevo" className="btn btn-sm btn-rancho mt-3">Registrar un ingreso de mercadería</Link>
            )}
          </div>
        </div>

        <div className="col-xl-4">
          <div className="tarjeta">
            <h2 className="h6 fw-bold mb-3">Por categoría</h2>
            <table className="table table-sm mb-0">
              <thead>
                <tr>
                  <th>Categoría</th>
                  <th className="text-end">Productos</th>
                  <th className="text-end">Reponer</th>
                  <th className="text-end">Ventas mes</th>
                </tr>
              </thead>
              <tbody>
                {c.categorias.map((cat) => (
                  <tr key={cat.nombre}>
                    <td>{cat.nombre}</td>
                    <td className="text-end">{cat.cantidad}</td>
                    <td className={`text-end ${cat.reponer ? 'text-danger fw-semibold' : ''}`}>{cat.reponer}</td>
                    <td className="text-end">{formatoPrecio(cat.ventasMes)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      </div>
    </>
  );
}

// ======================================================================
// Pestaña Pagos a proveedores
// ======================================================================
function Pagos({ c }) {
  const vencido = suma(c.facturasVencidas, (f) => f.saldo);
  const proximo = suma(c.facturasProximas, (f) => f.saldo);
  return (
    <>
      <div className="row g-3 mb-3">
        <div className="col-sm-6 col-xl-3">
          <Indicador titulo="Vencido" valor={formatoPrecio(vencido)} tono={vencido ? 'text-danger' : ''} detalle={`${c.facturasVencidas.length} facturas`} />
        </div>
        <div className="col-sm-6 col-xl-3">
          <Indicador titulo="Vence en 7 días" valor={formatoPrecio(proximo)} tono={proximo ? 'text-warning' : ''} detalle={`${c.facturasProximas.length} facturas`} />
        </div>
        <div className="col-sm-6 col-xl-3">
          <Indicador titulo="Deuda total" valor={formatoPrecio(c.deudaTotal)} detalle={`${c.pendientes.length} facturas pendientes`} />
        </div>
        <div className="col-sm-6 col-xl-3">
          <Indicador titulo="Pagado este mes" valor={formatoPrecio(c.pagadoMes)} detalle="a proveedores" />
        </div>
      </div>

      <div className="tarjeta">
        <div className="d-flex align-items-center mb-3">
          <h2 className="h6 fw-bold mb-0 me-auto">Facturas pendientes, por vencimiento</h2>
          <Link to="/facturas" className="btn btn-sm btn-rancho">Ir a Facturas para pagar</Link>
        </div>
        {c.pendientes.length === 0 ? (
          <Vacio>No hay facturas pendientes de pago.</Vacio>
        ) : (
          <div className="table-responsive">
            <table className="table table-sm align-middle mb-0">
              <thead>
                <tr>
                  <th>Vencimiento</th>
                  <th>Proveedor</th>
                  <th>Factura</th>
                  <th className="text-end">Importe</th>
                  <th className="text-end">Saldo</th>
                  <th>Estado</th>
                </tr>
              </thead>
              <tbody>
                {c.pendientes.map((f) => {
                  const proxima = c.facturasProximas.includes(f);
                  return (
                    <tr key={f.id} className={f.vencida ? 'table-danger' : proxima ? 'table-warning' : ''}>
                      <td>{f.vencimiento ? formatoFecha(f.vencimiento) : <span className="text-secondary">Sin vencimiento</span>}</td>
                      <td>{f.proveedor}</td>
                      <td>{f.numero}</td>
                      <td className="text-end">{formatoPrecio(f.importe)}</td>
                      <td className="text-end fw-semibold">{formatoPrecio(f.saldo)}</td>
                      <td>{f.vencida ? 'Vencida' : f.estado === 'PagoParcial' ? 'Pago parcial' : 'Pendiente'}</td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>
        )}
      </div>
    </>
  );
}
