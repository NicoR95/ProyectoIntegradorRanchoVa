import { useCallback, useEffect, useState } from 'react';
import { activarProducto, desactivarProducto, listarCategorias, listarProductos, obtenerProductoPorCodigo } from '../api/catalogo';
import ModalProducto from '../componentes/ModalProducto';
import ModalCategoria from '../componentes/ModalCategoria';
import { formatoCantidad, formatoMargen, formatoPrecio } from '../formato';

// CU-03 Gestionar productos y categorías (mockup 06 del Sprint 2)
export default function Productos() {
  const [categorias, setCategorias] = useState([]);
  const [productos, setProductos] = useState([]);
  const [texto, setTexto] = useState('');
  const [categoriaId, setCategoriaId] = useState(null);
  const [verInactivos, setVerInactivos] = useState(false);
  const [cargando, setCargando] = useState(true);
  const [error, setError] = useState('');
  const [modalProducto, setModalProducto] = useState(null); // null | 'nuevo' | producto
  const [modalCategoria, setModalCategoria] = useState(false);

  useEffect(() => {
    listarCategorias().then(setCategorias).catch((e) => setError(e.message));
  }, []);

  const cargar = useCallback(async () => {
    setCargando(true);
    try {
      setProductos(await listarProductos({ texto, categoriaId, incluirInactivos: verInactivos }));
      setError('');
    } catch (e) {
      setError(e.message);
    } finally {
      setCargando(false);
    }
  }, [texto, categoriaId, verInactivos]);

  // Busca al escribir, con una pequeña espera para no llamar a la API en cada tecla.
  useEffect(() => {
    const espera = setTimeout(cargar, 300);
    return () => clearTimeout(espera);
  }, [cargar]);

  // CP-49 y CP-50: el lector de código de barras "escribe" el código y envía Enter.
  // Con Enter se busca el código exacto y, si existe, se abre el producto.
  const buscarPorCodigo = async (e) => {
    if (e.key !== 'Enter' || !texto.trim()) return;
    e.preventDefault();
    try {
      setModalProducto(await obtenerProductoPorCodigo(texto));
      setError('');
    } catch (err) {
      setError(err.estado === 404 ? `No hay ningún producto activo con el código ${texto.trim()}.` : err.message);
    }
  };

  const cambiarEstado = async (p) => {
    const accion = p.activo ? 'desactivar' : 'activar';
    if (p.activo && !window.confirm(`¿Desactivar «${p.nombre}»? Dejará de aparecer en la venta, pero se conserva su historial.`)) return;
    try {
      await (p.activo ? desactivarProducto(p.id) : activarProducto(p.id));
      await cargar();
    } catch (e) {
      setError(`No se pudo ${accion}: ${e.message}`);
    }
  };

  const alGuardar = async () => {
    setModalProducto(null);
    await cargar();
  };

  return (
    <>
      <div className="d-flex align-items-center mb-3">
        <h1 className="h4 fw-bold mb-0 me-auto">Productos</h1>
        <button type="button" className="btn btn-outline-secondary me-2" onClick={() => setModalCategoria(true)}>
          Nueva categoría
        </button>
        <button type="button" className="btn btn-rancho" onClick={() => setModalProducto('nuevo')}>
          + Nuevo producto
        </button>
      </div>

      <div className="d-flex flex-wrap gap-2 mb-3">
        <input
          className="form-control"
          style={{ maxWidth: 320 }}
          placeholder="Buscar por nombre o escanear el código…"
          aria-label="Buscar producto"
          value={texto}
          onChange={(e) => setTexto(e.target.value)}
          onKeyDown={buscarPorCodigo}
        />
        <div className="form-check form-switch align-self-center ms-2">
          <input
            id="verInactivos"
            className="form-check-input"
            type="checkbox"
            checked={verInactivos}
            onChange={(e) => setVerInactivos(e.target.checked)}
          />
          <label htmlFor="verInactivos" className="form-check-label">Mostrar inactivos</label>
        </div>
      </div>

      <div className="d-flex flex-wrap gap-2 mb-3">
        <button
          type="button"
          className={`btn btn-sm ${categoriaId === null ? 'btn-rancho' : 'btn-outline-secondary'}`}
          onClick={() => setCategoriaId(null)}
        >
          Todas
        </button>
        {categorias.map((c) => (
          <button
            type="button"
            key={c.id}
            className={`btn btn-sm ${categoriaId === c.id ? 'btn-rancho' : 'btn-outline-secondary'}`}
            onClick={() => setCategoriaId(c.id)}
          >
            {c.nombre}
          </button>
        ))}
      </div>

      {error && <div className="alert alert-danger">{error}</div>}

      <div className="tarjeta p-0 table-responsive">
        <table className="table align-middle mb-0">
          <thead>
            <tr>
              <th>Código</th>
              <th>Producto</th>
              <th>Categoría</th>
              <th>Unidad</th>
              <th className="text-end">Costo ref.</th>
              <th className="text-end">Precio</th>
              <th className="text-end">Margen</th>
              <th className="text-end">Stock</th>
              <th>Estado</th>
              <th />
            </tr>
          </thead>
          <tbody>
            {!cargando && productos.length === 0 && (
              <tr>
                <td colSpan="10" className="text-center text-secondary py-4">
                  No hay productos para mostrar.
                </td>
              </tr>
            )}
            {productos.map((p) => (
              <tr key={p.id} className={p.activo ? '' : 'text-secondary'}>
                <td>{p.codigo}</td>
                <td>{p.nombre}</td>
                <td>{p.categoria}</td>
                <td>{p.unidad === 'Kg' ? 'kg' : 'unidad'}</td>
                <td className="text-end">{formatoPrecio(p.costoReferencia)}</td>
                <td className="text-end">{formatoPrecio(p.precioVenta)}</td>
                <td className="text-end">{formatoMargen(p.margen)}</td>
                <td className={`text-end ${p.bajoMinimo ? 'text-danger fw-semibold' : ''}`}>
                  {formatoCantidad(p.stockActual, p.unidad)}
                </td>
                <td>
                  <span className={`badge ${p.activo ? 'text-bg-success' : 'text-bg-secondary'}`}>
                    {p.activo ? 'Activo' : 'Inactivo'}
                  </span>
                </td>
                <td className="text-end text-nowrap">
                  <button type="button" className="btn btn-sm btn-outline-secondary me-1" onClick={() => setModalProducto(p)}>
                    Editar
                  </button>
                  <button type="button" className="btn btn-sm btn-outline-secondary" onClick={() => cambiarEstado(p)}>
                    {p.activo ? 'Desactivar' : 'Activar'}
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <p className="text-secondary small mt-2">
        {productos.length} productos · El stock en rojo está por debajo del mínimo.
      </p>

      {modalProducto && (
        <ModalProducto
          producto={modalProducto === 'nuevo' ? null : modalProducto}
          categorias={categorias.filter((c) => c.activa)}
          onCerrar={() => setModalProducto(null)}
          onGuardado={alGuardar}
        />
      )}
      {modalCategoria && (
        <ModalCategoria
          onCerrar={() => setModalCategoria(false)}
          onGuardada={(c) => {
            setCategorias([...categorias, c]);
            setModalCategoria(false);
          }}
        />
      )}
    </>
  );
}
