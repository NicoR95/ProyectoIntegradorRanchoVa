import { Link } from 'react-router-dom';
import { useAuth } from '../auth/AuthContext';
import { useAlertasStock } from '../hooks/useAlertasStock';
import { formatoCantidad } from '../formato';

export const NIVELES = {
  Negativo: { texto: 'Negativo', clase: 'text-bg-danger', ayuda: 'Se vendió más de lo que había (RN-01): revisar el conteo.' },
  SinStock: { texto: 'Sin stock', clase: 'text-bg-danger', ayuda: 'No queda nada en el local.' },
  Bajo: { texto: 'Bajo mínimo', clase: 'text-bg-warning', ayuda: 'Queda menos que el mínimo definido.' },
};

// CU-12 Consultar alertas de stock mínimo (RF-09): lista persistente para ambos roles.
export default function AlertasStock() {
  const { esAdministrador } = useAuth();
  const { alertas, error, actualizar } = useAlertasStock();
  const cuenta = (nivel) => alertas.filter((a) => a.nivel === nivel).length;

  return (
    <>
      <div className="d-flex flex-wrap align-items-center gap-2 mb-3">
        <h1 className="h4 fw-bold mb-0 me-auto">Alertas de stock</h1>
        <button type="button" className="btn btn-outline-secondary" onClick={actualizar}>Actualizar</button>
        <Link to="/ingresos/nuevo" className="btn btn-rancho">Recibir mercadería</Link>
      </div>
      {error && <div className="alert alert-danger">{error}</div>}

      {alertas.length === 0 ? (
        <div className="tarjeta text-center py-5">
          <div className="fs-1">✓</div>
          <div className="fw-semibold">Todo el stock está por encima del mínimo.</div>
          <div className="small text-secondary">La lista se actualiza sola con cada venta, ingreso o merma.</div>
        </div>
      ) : (
        <>
          <div className="row g-3 mb-3">
            {Object.entries(NIVELES).map(([nivel, n]) => (
              <div className="col-4" key={nivel}>
                <div className="tarjeta">
                  <div className="small text-secondary">{n.texto}</div>
                  <div className={`dato ${nivel === 'Bajo' ? '' : 'text-danger'}`}>{cuenta(nivel)}</div>
                </div>
              </div>
            ))}
          </div>
          <div className="tarjeta p-0 table-responsive">
            <table className="table align-middle mb-0">
              <thead>
                <tr>
                  <th>Producto</th>
                  <th>Categoría</th>
                  <th className="text-end">Stock</th>
                  <th className="text-end">Mínimo</th>
                  <th className="text-end">Para llegar al mínimo</th>
                  <th>Estado</th>
                  {esAdministrador && <th />}
                </tr>
              </thead>
              <tbody>
                {alertas.map((a) => (
                  <tr key={a.productoId}>
                    <td>
                      <div className="fw-semibold">{a.nombre}</div>
                      <small className="text-secondary">{a.codigo}</small>
                    </td>
                    <td>{a.categoria}</td>
                    <td className={`text-end ${a.stockActual < 0 ? 'text-danger fw-semibold' : ''}`}>{formatoCantidad(a.stockActual, a.unidad)}</td>
                    <td className="text-end text-secondary">{formatoCantidad(a.stockMinimo, a.unidad)}</td>
                    <td className="text-end fw-semibold">{formatoCantidad(a.faltante, a.unidad)}</td>
                    <td>
                      <span className={`badge ${NIVELES[a.nivel].clase}`} title={NIVELES[a.nivel].ayuda}>{NIVELES[a.nivel].texto}</span>
                    </td>
                    {esAdministrador && (
                      <td className="text-end">
                        <Link to={`/movimientos?producto=${a.productoId}`} className="btn btn-sm btn-outline-secondary">Ver movimientos</Link>
                      </td>
                    )}
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </>
      )}
    </>
  );
}

// Resumen para el panel de inicio (cajero y administrador)
export function ResumenAlertas() {
  const { alertas } = useAlertasStock();
  if (alertas.length === 0) return null;
  const urgentes = alertas.filter((a) => a.nivel !== 'Bajo').length;
  return (
    <div className={`tarjeta alerta-stock ${urgentes ? 'urgente' : ''}`}>
      <div className="d-flex flex-wrap align-items-center gap-2">
        <div className="me-auto">
          <div className="fw-bold">
            {alertas.length} {alertas.length === 1 ? 'producto por debajo' : 'productos por debajo'} del stock mínimo
          </div>
          <div className="small text-secondary">
            {alertas.slice(0, 5).map((a) => a.nombre).join(', ')}
            {alertas.length > 5 && ` y ${alertas.length - 5} más`}
            {urgentes > 0 && ` · ${urgentes} sin stock o negativos`}
          </div>
        </div>
        <Link to="/alertas" className="btn btn-sm btn-outline-secondary">Ver alertas</Link>
      </div>
    </div>
  );
}
