import { useEffect, useMemo, useRef, useState } from 'react';
import { listarProductos } from '../api/catalogo';
import { registrarMermas } from '../api/stock';
import { formatoCantidad, formatoPrecio } from '../formato';

// Turnos de reposición (RNF-08): antes de abrir, a media tarde y al cerrar.
const TURNOS = [
  { valor: 'Apertura', texto: 'Apertura' },
  { valor: 'MediaTarde', texto: 'Media tarde' },
  { valor: 'Cierre', texto: 'Cierre' },
];

// Motivos de la merma (RN-09). «Otro» pide un comentario.
const MOTIVOS = [
  { valor: 'Deterioro', texto: 'Deterioro' },
  { valor: 'Rotura', texto: 'Rotura' },
  { valor: 'Vencimiento', texto: 'Vencimiento' },
  { valor: 'Otro', texto: 'Otro…' },
];

// Propone el turno según la hora: antes de las 11, apertura; antes de las 17, media tarde; después, cierre.
const turnoSegunHora = () => {
  const h = new Date().getHours();
  return h < 11 ? 'Apertura' : h < 17 ? 'MediaTarde' : 'Cierre';
};

const leerNumero = (texto) => Number(String(texto).trim().replace(',', '.'));
let siguienteClave = 1;

// CU-06 Registrar merma: se cargan juntas todas las mermas anotadas en un turno de reposición.
export default function Mermas() {
  const [productos, setProductos] = useState([]);
  const [turno, setTurno] = useState(turnoSegunHora);
  const [busqueda, setBusqueda] = useState('');
  const [lineas, setLineas] = useState([]);
  const [error, setError] = useState('');
  const [resultado, setResultado] = useState(null);
  const [guardando, setGuardando] = useState(false);
  const campoBusqueda = useRef(null);
  const camposCantidad = useRef({});

  useEffect(() => {
    listarProductos({})
      .then((lista) => setProductos(lista.filter((p) => p.activo).sort((a, b) => a.nombre.localeCompare(b.nombre))))
      .catch((e) => setError(e.message));
  }, []);

  const sugerencias = useMemo(() => {
    const t = busqueda.trim().toLowerCase();
    if (!t) return [];
    return productos.filter((p) => p.nombre.toLowerCase().includes(t) || p.codigo.toLowerCase().includes(t)).slice(0, 8);
  }, [productos, busqueda]);

  const agregar = (producto) => {
    setBusqueda('');
    setError('');
    setResultado(null);
    const existente = lineas.find((l) => l.producto.id === producto.id);
    if (existente) {
      camposCantidad.current[existente.clave]?.focus();
      return;
    }
    const clave = siguienteClave++;
    // Si el producto tiene peso promedio por pieza, por defecto se cuentan piezas (RN-16): es lo que anota quien repone.
    const enPiezas = producto.unidad === 'Kg' && producto.pesoPromedioPieza != null;
    setLineas((actuales) => [...actuales, { clave, producto, cantidad: '', enPiezas, motivo: 'Deterioro', comentario: '' }]);
    setTimeout(() => camposCantidad.current[clave]?.focus(), 0);
  };

  const cambiar = (clave, cambios) => setLineas((actuales) => actuales.map((l) => (l.clave === clave ? { ...l, ...cambios } : l)));
  const quitar = (clave) => setLineas((actuales) => actuales.filter((l) => l.clave !== clave));

  // Enter en el buscador: el lector escribe el código y manda Enter.
  const alEnter = (e) => {
    if (e.key !== 'Enter') return;
    e.preventDefault();
    const t = busqueda.trim().toLowerCase();
    if (!t) return;
    const exacto = productos.find((p) => p.codigo.toLowerCase() === t);
    if (exacto) agregar(exacto);
    else if (sugerencias.length === 1) agregar(sugerencias[0]);
    else if (sugerencias.length === 0) setError(`No hay ningún producto activo con el código o nombre «${busqueda.trim()}».`);
  };

  // Cantidad en kg o unidades que se descuenta (para mostrar la pérdida estimada).
  const kilosOUnidades = (l) => {
    const n = leerNumero(l.cantidad);
    if (!(n > 0)) return 0;
    return l.enPiezas ? n * l.producto.pesoPromedioPieza : n;
  };
  const perdida = (l) => (l.producto.costoReferencia ?? 0) * kilosOUnidades(l);
  const total = lineas.reduce((t, l) => t + perdida(l), 0);

  // Validación en pantalla; el servidor vuelve a validar todo (RN-09, RN-12, RN-16).
  const validar = () => {
    for (const l of lineas) {
      const n = leerNumero(l.cantidad);
      if (!(n > 0)) return `${l.producto.nombre}: ingresá la cantidad.`;
      if ((l.enPiezas || l.producto.unidad === 'Unidad') && !Number.isInteger(n))
        return `${l.producto.nombre}: la cantidad de ${l.enPiezas ? 'piezas' : 'unidades'} debe ser entera.`; // CP-33
      if (l.motivo === 'Otro' && !l.comentario.trim()) return `${l.producto.nombre}: escribí el motivo.`; // CP-32
    }
    return null;
  };

  const confirmar = async () => {
    const problema = validar();
    if (problema) {
      setError(problema);
      return;
    }
    setGuardando(true);
    setError('');
    try {
      const movimientos = await registrarMermas({
        turno,
        lineas: lineas.map((l) => ({
          productoId: l.producto.id,
          cantidad: l.enPiezas ? null : leerNumero(l.cantidad),
          piezas: l.enPiezas ? leerNumero(l.cantidad) : null,
          motivo: l.motivo,
          comentario: l.comentario.trim() || null,
        })),
      });
      setResultado({ cantidad: movimientos.length, perdida: total, turno: TURNOS.find((t) => t.valor === turno).texto });
      setLineas([]);
      // El stock cambió: se recarga la lista para las próximas mermas.
      listarProductos({}).then((lista) => setProductos(lista.filter((p) => p.activo).sort((a, b) => a.nombre.localeCompare(b.nombre))));
      campoBusqueda.current?.focus();
    } catch (e) {
      setError(e.message);
    } finally {
      setGuardando(false);
    }
  };

  return (
    <>
      <div className="d-flex flex-wrap align-items-center gap-2 mb-3">
        <h1 className="h4 fw-bold mb-0 me-auto">Registrar merma</h1>
        <div className="btn-group" role="group" aria-label="Turno de reposición">
          {TURNOS.map((t) => (
            <button key={t.valor} type="button" className={`btn ${turno === t.valor ? 'btn-rancho' : 'btn-outline-secondary'}`} onClick={() => setTurno(t.valor)}>
              {t.texto}
            </button>
          ))}
        </div>
      </div>

      {resultado && (
        <div className="alert alert-success py-2">
          Se registraron {resultado.cantidad} mermas del turno {resultado.turno.toLowerCase()} · pérdida estimada {formatoPrecio(resultado.perdida)}.
        </div>
      )}
      {error && <div className="alert alert-danger py-2">{error}</div>}

      <div className="tarjeta mb-3 position-relative">
        <input
          ref={campoBusqueda}
          className="form-control form-control-lg"
          placeholder="Escaneá el código o escribí el nombre del producto"
          aria-label="Buscar producto"
          autoFocus
          autoComplete="off"
          value={busqueda}
          onChange={(e) => setBusqueda(e.target.value)}
          onKeyDown={alEnter}
        />
        {sugerencias.length > 0 && (
          <div className="list-group position-absolute start-0 end-0 mx-3 shadow-sm" style={{ zIndex: 10 }}>
            {sugerencias.map((p) => (
              <button key={p.id} type="button" className="list-group-item list-group-item-action d-flex" onClick={() => agregar(p)}>
                <span className="me-auto">{p.nombre}</span>
                <small className="text-secondary">
                  {p.codigo} · stock {formatoCantidad(p.stockActual, p.unidad)}
                </small>
              </button>
            ))}
          </div>
        )}
      </div>

      <div className="tarjeta">
        {lineas.length === 0 ? (
          <p className="text-secondary text-center py-4 mb-0">Buscá cada producto que se tiró y anotá la cantidad. Se registran todos juntos al final.</p>
        ) : (
          <div className="table-responsive">
            <table className="table align-middle mb-0">
              <thead>
                <tr>
                  <th>Producto</th>
                  <th style={{ width: 230 }}>Cantidad</th>
                  <th style={{ width: 220 }}>Motivo</th>
                  <th className="text-end">Pérdida est.</th>
                  <th />
                </tr>
              </thead>
              <tbody>
                {lineas.map((l) => {
                  const puedePiezas = l.producto.unidad === 'Kg' && l.producto.pesoPromedioPieza != null;
                  return (
                    <tr key={l.clave}>
                      <td>
                        {l.producto.nombre}
                        <div className="small text-secondary">stock {formatoCantidad(l.producto.stockActual, l.producto.unidad)}</div>
                      </td>
                      <td>
                        <div className="input-group">
                          <input
                            ref={(el) => (camposCantidad.current[l.clave] = el)}
                            inputMode="decimal"
                            className="form-control text-end"
                            value={l.cantidad}
                            onChange={(e) => cambiar(l.clave, { cantidad: e.target.value })}
                            onKeyDown={(e) => e.key === 'Enter' && campoBusqueda.current?.focus()}
                            aria-label={`Cantidad de ${l.producto.nombre}`}
                          />
                          {puedePiezas ? (
                            <button type="button" className="btn btn-outline-secondary" onClick={() => cambiar(l.clave, { enPiezas: !l.enPiezas })} title="Cambiar entre piezas y kg">
                              {l.enPiezas ? 'piezas' : 'kg'}
                            </button>
                          ) : (
                            <span className="input-group-text">{l.producto.unidad === 'Kg' ? 'kg' : 'u.'}</span>
                          )}
                        </div>
                        {l.enPiezas && kilosOUnidades(l) > 0 && (
                          <div className="small text-secondary">≈ {formatoCantidad(Math.round(kilosOUnidades(l) * 1000) / 1000, 'Kg')}</div>
                        )}
                      </td>
                      <td>
                        <select className="form-select" value={l.motivo} onChange={(e) => cambiar(l.clave, { motivo: e.target.value })} aria-label="Motivo">
                          {MOTIVOS.map((m) => (
                            <option key={m.valor} value={m.valor}>{m.texto}</option>
                          ))}
                        </select>
                        {l.motivo === 'Otro' && (
                          <input className="form-control form-control-sm mt-1" placeholder="¿Cuál?" value={l.comentario} onChange={(e) => cambiar(l.clave, { comentario: e.target.value })} aria-label="Motivo" />
                        )}
                      </td>
                      <td className="text-end">{l.producto.costoReferencia != null ? formatoPrecio(perdida(l)) : <span className="text-secondary small">sin costo</span>}</td>
                      <td className="text-end">
                        <button type="button" className="btn btn-sm btn-link text-danger" onClick={() => quitar(l.clave)}>Quitar</button>
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>
        )}

        {lineas.length > 0 && (
          <div className="d-flex flex-wrap align-items-center gap-3 mt-3">
            <span className="text-secondary me-auto">
              {lineas.length} productos · pérdida estimada <span className="fw-bold text-dark">{formatoPrecio(total)}</span> (a costo de referencia)
            </span>
            <button type="button" className="btn btn-outline-secondary" onClick={() => setLineas([])} disabled={guardando}>
              Descartar
            </button>
            <button type="button" className="btn btn-rancho btn-lg" onClick={confirmar} disabled={guardando}>
              {guardando ? 'Registrando…' : `Registrar ${lineas.length} ${lineas.length === 1 ? 'merma' : 'mermas'}`}
            </button>
          </div>
        )}
      </div>
    </>
  );
}
