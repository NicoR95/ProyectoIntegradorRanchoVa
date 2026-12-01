import { Navigate } from 'react-router-dom';
import { useAuth } from '../auth/AuthContext';

// Protege las pantallas en el front-end. La protección real está en la API (RNF-01):
// aunque alguien fuerce la URL, el servidor rechaza las operaciones que su rol no permite.
export default function RutaProtegida({ children, soloAdministrador = false }) {
  const { estado, esAdministrador } = useAuth();

  if (estado === 'cargando') {
    return (
      <div className="d-flex justify-content-center align-items-center vh-100">
        <div className="spinner-border text-success" role="status">
          <span className="visually-hidden">Cargando…</span>
        </div>
      </div>
    );
  }
  if (estado === 'nuevaContrasena') return <Navigate to="/nueva-contrasena" replace />;
  if (estado !== 'autenticado') return <Navigate to="/login" replace />;
  if (soloAdministrador && !esAdministrador) return <Navigate to="/" replace />;

  return children;
}
