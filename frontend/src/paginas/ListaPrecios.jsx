import { useEffect, useMemo, useRef, useState } from 'react';
import { createPortal } from 'react-dom';
import { listarProductos } from '../api/catalogo';
import { obtenerDatosComercio } from '../api/ventas';
import { formatoPrecio } from '../formato';

const ORDEN = ['Frutas', 'Verduras', 'Almacén', 'Bebidas', 'Mascotas', 'Naturales'];
const unidad = (p) => (p.unidad === 'Kg' ? 'kg' : 'c/u');

// RF-17 Lista de precios: el mostrador elige las categorías y la imprime en A4 con los precios vigentes.
export default function ListaPrecios() {
  const [productos, setProductos] = useState([]);
  const [comercio, setComercio] = useState(null);
  const [elegidas, setElegidas] = useState(new Set(['Frutas', 'Verduras']));
  const [imprimiendo, setImprimiendo] = useState(false);
  const [error, setError] = useState('');

  useEffect(() => {
    listarProductos({})
      .then((l) => setProductos(l.filter((p) => p.activo)))
      .catch((e) => setError(e.message));
    obtenerDatosComercio().then(setComercio).catch(() => setComercio(null));
  }, []);

  const categorias = useMemo(() => {
    const nombres = [...new Set(productos.map((p) => p.categoria))];
    return nombres.sort((a, b) => (ORDEN.indexOf(a) + 1 || 99) - (ORDEN.indexOf(b) + 1 || 99) || a.localeCompare(b));
  }, [productos]);

  const grupos = useMemo(
    () =>
      categorias
        .filter((c) => elegidas.has(c))
        .map((c) => ({ categoria: c, productos: productos.filter((p) => p.categoria === c).sort((a, b) => a.nombre.localeCompare(b.nombre)) })),
    [categorias, elegidas, productos],
  );

  const alternar = (c) => {
    const nueva = new Set(elegidas);
    if (nueva.has(c)) nueva.delete(c);
    else nueva.add(c);
    setElegidas(nueva);
  };

  const cantidad = grupos.reduce((t, g) => t + g.productos.length, 0);

  return (
    <>
      <div className="d-flex flex-wrap align-items-center gap-2 mb-3">
        <h1 className="h4 fw-bold mb-0 me-auto">Lista de precios</h1>
        <button type="button" className="btn btn-rancho btn-lg" onClick={() => setImprimiendo(true)} disabled={cantidad === 0}>
          Imprimir ({cantidad} productos)
        </button>
      </div>
      {error && <div className="alert alert-danger py-2">{error}</div>}

      <div className="tarjeta mb-3">
        <div className="small fw-semibold mb-2">Categorías a imprimir</div>
        <div className="d-flex flex-wrap gap-2">
          {categorias.map((c) => (
            <button key={c} type="button" className={`btn ${elegidas.has(c) ? 'btn-rancho' : 'btn-outline-secondary'}`} onClick={() => alternar(c)} aria-pressed={elegidas.has(c)}>
              {elegidas.has(c) ? '✓ ' : ''}
              {c}
            </button>
          ))}
          <button type="button" className="btn btn-outline-secondary" onClick={() => setElegidas(new Set(categorias))}>Todas</button>
          <button type="button" className="btn btn-outline-secondary" onClick={() => setElegidas(new Set())}>Ninguna</button>
        </div>
      </div>

      <div className="row g-3">
        {grupos.map((g) => (
          <div key={g.categoria} className="col-md-6 col-xl-4">
            <div className="tarjeta h-100">
              <h2 className="h6 fw-bold">{g.categoria}</h2>
              <table className="table table-sm mb-0">
                <tbody>
                  {g.productos.map((p) => (
                    <tr key={p.id}>
                      <td>{p.nombre}</td>
                      <td className="text-end fw-semibold text-nowrap">
                        {formatoPrecio(p.precioVenta)} <small className="text-secondary fw-normal">{unidad(p)}</small>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        ))}
      </div>

      {imprimiendo && <ImprimirLista grupos={grupos} comercio={comercio} onImpreso={() => setImprimiendo(false)} />}
    </>
  );
}

// Pone la lista en el área de impresión (hoja A4) y abre la impresión del navegador.
function ImprimirLista({ grupos, comercio, onImpreso }) {
  const alTerminar = useRef(onImpreso);
  alTerminar.current = onImpreso;

  useEffect(() => {
    const espera = setTimeout(() => {
      window.print();
      alTerminar.current?.();
    }, 150);
    return () => clearTimeout(espera);
  }, []);

  const destino = document.getElementById('area-impresion');
  if (!destino) return null;
  const ahora = new Date().toLocaleString('es-UY', { day: '2-digit', month: '2-digit', year: 'numeric', hour: '2-digit', minute: '2-digit' });

  return createPortal(
    <div className="hoja-a4">
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'baseline' }}>
        <h1>Lista de precios · {comercio?.nombreFantasia ?? 'RanchoVa!'}</h1>
        <span style={{ fontSize: '9pt' }}>Precios vigentes al {ahora}</span>
      </div>
      <div className="columnas">
        {grupos.map((g) => (
          <div key={g.categoria}>
            <h2>{g.categoria}</h2>
            <table>
              <tbody>
                {g.productos.map((p) => (
                  <tr key={p.id}>
                    <td>{p.nombre}</td>
                    <td className="precio">
                      {formatoPrecio(p.precioVenta)} {unidad(p)}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        ))}
      </div>
    </div>,
    destino,
  );
}
