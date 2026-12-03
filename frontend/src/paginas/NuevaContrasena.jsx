import { useState } from 'react';
import { Navigate, useNavigate } from 'react-router-dom';
import { useAuth } from '../auth/AuthContext';
import { politicaContrasena } from '../config';

// CU-01, flujo 2b: primer ingreso con contraseña temporal (mockup 02)
export default function NuevaContrasena() {
  const { estado, confirmarNuevaContrasena, cerrarSesion } = useAuth();
  const navigate = useNavigate();
  const [nueva, setNueva] = useState('');
  const [repetida, setRepetida] = useState('');
  const [error, setError] = useState('');
  const [enviando, setEnviando] = useState(false);

  if (estado === 'autenticado') return <Navigate to="/" replace />;
  if (estado !== 'nuevaContrasena') return <Navigate to="/login" replace />;

  const reglas = [
    ...politicaContrasena.map((r) => ({ texto: r.texto, cumple: r.cumple(nueva) })),
    { texto: 'Las contraseñas coinciden', cumple: nueva.length > 0 && nueva === repetida },
  ];
  const valida = reglas.every((r) => r.cumple);

  const enviar = async (e) => {
    e.preventDefault();
    if (!valida) return;
    setError('');
    setEnviando(true);
    try {
      await confirmarNuevaContrasena(nueva);
      navigate('/', { replace: true });
    } catch (err) {
      setError(err.message);
    } finally {
      setEnviando(false);
    }
  };

  return (
    <div className="fondo-login d-flex align-items-center justify-content-center">
      <form className="tarjeta-login" onSubmit={enviar} noValidate>
        <h1 className="h4 fw-bold">Elegí tu contraseña</h1>
        <p className="text-secondary small mb-4">
          Es tu primer ingreso. Reemplazá la contraseña temporal que te dio el Administrador.
        </p>

        {error && <div className="alert alert-danger py-2">{error}</div>}

        <div className="mb-3">
          <label htmlFor="nueva" className="form-label fw-semibold small">
            Nueva contraseña
          </label>
          <input
            id="nueva"
            type="password"
            className="form-control form-control-lg"
            autoComplete="new-password"
            value={nueva}
            onChange={(e) => setNueva(e.target.value)}
            autoFocus
          />
        </div>
        <div className="mb-3">
          <label htmlFor="repetida" className="form-label fw-semibold small">
            Repetir contraseña
          </label>
          <input
            id="repetida"
            type="password"
            className="form-control form-control-lg"
            autoComplete="new-password"
            value={repetida}
            onChange={(e) => setRepetida(e.target.value)}
          />
        </div>

        <ul className="list-unstyled small mb-4">
          {reglas.map((r) => (
            <li key={r.texto} className={r.cumple ? 'text-success' : 'text-secondary'}>
              {r.cumple ? '✓' : '○'} {r.texto}
            </li>
          ))}
        </ul>

        <button type="submit" className="btn btn-rancho btn-lg w-100" disabled={!valida || enviando}>
          {enviando ? 'Guardando…' : 'Guardar e ingresar'}
        </button>
        <button
          type="button"
          className="btn btn-link w-100 mt-2 text-secondary"
          onClick={async () => {
            await cerrarSesion();
            navigate('/login', { replace: true });
          }}
        >
          Volver al inicio de sesión
        </button>
      </form>
    </div>
  );
}
