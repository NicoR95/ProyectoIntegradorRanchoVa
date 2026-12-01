import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { useAuth } from '../auth/AuthContext';
import { listarProductos } from '../api/catalogo';
import { formatoCantidad } from '../formato';

const accesosCajero = [
  { titulo: 'Nueva venta', detalle: 'Atajo: F2', disponible: 'Incremento 2' },
  { titulo: 'Registrar merma', detalle: 'Producto dañado o vencido', disponible: 'Próximo sprint' },
  { titulo: 'Cerrar caja', detalle: 'Arqueo del día', disponible: 'Incremento 2' },
];

// Panel general según el rol (mockups 03 y 04 del Sprint 2)
export default function Inicio() {
  const { esAdministrador } = useAuth();
  const [productos, setProductos] = useState([]);
  const [error, setError] = useState('');

  useEffect(() => {
    listarProductos()
      .then(setProductos)
      .catch((e) => setError(e.message));
  }, []);

  const bajoMinimo = productos.filter((p) => p.bajoMinimo);

  return (
    <>
      <h1 className="h4 fw-bold mb-4">Inicio</h1>
      {error && <div className="alert alert-danger">{error}</div>}

      {esAdministrador ? (
        <div className="row g-3 mb-4">
          <div className="col-md-4">
            <div className="tarjeta">
              <div className="text-secondary small">Productos activos</div>
              <div className="dato">{productos.length}</div>
              <Link to="/productos" className="small">
                Ver catálogo
              </Link>
            </div>
          </div>
          <div className="col-md-4">
            <div className="tarjeta">
              <div className="text-secondary small">Bajo stock mínimo</div>
              <div className={`dato ${bajoMinimo.length ? 'text-danger' : ''}`}>{bajoMinimo.length}</div>
            </div>
          </div>
        </div>
      ) : (
        <div className="row g-3 mb-4">
          {accesosCajero.map((a) => (
            <div className="col-md-4" key={a.titulo}>
              <div className="tarjeta text-center py-4 deshabilitada" title={`Disponible en: ${a.disponible}`}>
                <div className="h5 fw-bold mb-1">{a.titulo}</div>
                <div className="text-secondary small">{a.detalle}</div>
                <span className="badge text-bg-light mt-2">Próximamente</span>
              </div>
            </div>
          ))}
        </div>
      )}

      <div className="tarjeta">
        <h2 className="h6 fw-bold mb-3">Productos por debajo del mínimo</h2>
        {bajoMinimo.length === 0 ? (
          <p className="text-secondary mb-0">No hay productos por debajo del mínimo.</p>
        ) : (
          <table className="table table-sm align-middle mb-0">
            <thead>
              <tr>
                <th>Producto</th>
                <th>Categoría</th>
                <th className="text-end">Stock</th>
                <th className="text-end">Mínimo</th>
              </tr>
            </thead>
            <tbody>
              {bajoMinimo.map((p) => (
                <tr key={p.id}>
                  <td>{p.nombre}</td>
                  <td>{p.categoria}</td>
                  <td className="text-end text-danger">{formatoCantidad(p.stockActual, p.unidad)}</td>
                  <td className="text-end">{formatoCantidad(p.stockMinimo, p.unidad)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </div>
    </>
  );
}
