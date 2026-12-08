import { useState } from 'react';
import { Navigate, useNavigate } from 'react-router-dom';
import { useAuth } from '../auth/AuthContext';

// CU-01 Iniciar sesión (mockup 01)
export default function Login() {
  const { estado, aviso, iniciarSesion } = useAuth();
  const navigate = useNavigate();
  const [usuario, setUsuario] = useState('');
  const [contrasena, setContrasena] = useState('');
  const [error, setError] = useState('');
  const [enviando, setEnviando] = useState(false);

  if (estado === 'autenticado') return <Navigate to="/" replace />;

  const enviar = async (e) => {
    e.preventDefault();
    if (!usuario.trim() || !contrasena) {
      setError('Completá el usuario y la contraseña.'); // flujo 1a
      return;
    }
    setError('');
    setEnviando(true);
    try {
      const resultado = await iniciarSesion(usuario, contrasena);
      navigate(resultado === 'nuevaContrasena' ? '/nueva-contrasena' : '/', { replace: true });
    } catch (err) {
      setError(err.message);
    } finally {
      setEnviando(false);
    }
  };

  return (
    <div className="fondo-login d-flex align-items-center justify-content-center">
      <form className="tarjeta-login" onSubmit={enviar} noValidate>
        <div className="text-center mb-4">
          <div className="logo-login">
            Rancho<span>Va!</span>
          </div>
          <div className="text-secondary small">Verdulería El Rancho · Sistema de gestión</div>
        </div>

        {error && (
          <div className="alert alert-danger py-2" role="alert">
            {error}
          </div>
        )}
        {!error && aviso && (
          <div className="alert alert-warning py-2" role="status">
            {aviso}
          </div>
        )}

        <div className="mb-3">
          <label htmlFor="usuario" className="form-label fw-semibold small">
            Usuario
          </label>
          <input
            id="usuario"
            className="form-control form-control-lg"
            autoComplete="username"
            value={usuario}
            onChange={(e) => setUsuario(e.target.value)}
            autoFocus
          />
        </div>
        <div className="mb-4">
          <label htmlFor="contrasena" className="form-label fw-semibold small">
            Contraseña
          </label>
          <input
            id="contrasena"
            type="password"
            className="form-control form-control-lg"
            autoComplete="current-password"
            value={contrasena}
            onChange={(e) => setContrasena(e.target.value)}
          />
        </div>
        <button type="submit" className="btn btn-rancho btn-lg w-100" disabled={enviando}>
          {enviando ? 'Ingresando…' : 'Ingresar'}
        </button>
        <p className="text-center text-secondary small mt-3 mb-0">
          ¿Olvidaste tu contraseña? Pedile al Administrador que la restablezca.
        </p>
      </form>
    </div>
  );
}
