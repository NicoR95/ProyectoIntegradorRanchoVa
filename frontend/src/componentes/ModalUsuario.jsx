import { useState } from 'react';
import { actualizarUsuario, crearUsuario, restablecerContrasena } from '../api/usuarios';
import { politicaContrasena } from '../config';

// Sugiere una contraseña temporal de 10 caracteres con letras y números (sin 0/O ni 1/l/I, que se confunden al dictarla).
function sugerirContrasena() {
  const letras = 'abcdefghjkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ';
  const numeros = '23456789';
  const azar = (texto) => texto[crypto.getRandomValues(new Uint32Array(1))[0] % texto.length];
  const caracteres = [...Array(6)].map(() => azar(letras)).concat([...Array(4)].map(() => azar(numeros)));
  return caracteres.sort(() => crypto.getRandomValues(new Uint32Array(1))[0] / 2 ** 32 - 0.5).join('');
}

function CampoContrasenaTemporal({ valor, onCambiar }) {
  return (
    <div>
      <label htmlFor="temporal" className="form-label small fw-semibold">Contraseña temporal</label>
      <div className="input-group">
        <input id="temporal" className="form-control font-monospace" value={valor} onChange={(e) => onCambiar(e.target.value)} autoComplete="off" />
        <button type="button" className="btn btn-outline-secondary" onClick={() => onCambiar(sugerirContrasena())}>
          Generar
        </button>
      </div>
      <div className="form-text">
        {politicaContrasena.map((r) => r.texto).join(' · ')}. Se la das al usuario y la cambia en su primer ingreso.
      </div>
    </div>
  );
}

const cumplePolitica = (c) => politicaContrasena.every((r) => r.cumple(c));

/**
 * CU-02 Gestionar usuarios y roles.
 * modo 'nuevo': flujo básico (nombre, usuario, rol y contraseña temporal).
 * modo 'editar': flujo 1a (nombre y rol; el nombre de usuario no cambia).
 * modo 'contrasena': flujo 1a (restablecer la contraseña).
 */
export default function ModalUsuario({ modo, usuario, onCerrar, onGuardado }) {
  const [datos, setDatos] = useState({
    nombreUsuario: usuario?.nombreUsuario ?? '',
    nombreCompleto: usuario?.nombreCompleto ?? '',
    rol: usuario?.rol ?? 'Cajero',
    contrasenaTemporal: modo === 'editar' ? '' : sugerirContrasena(),
  });
  const [error, setError] = useState('');
  const [guardando, setGuardando] = useState(false);

  const cambiar = (campo) => (valor) => setDatos({ ...datos, [campo]: valor });

  // Validación en pantalla; el servidor vuelve a validar todo.
  const validar = () => {
    if (modo === 'nuevo' && !datos.nombreUsuario.trim()) return 'El nombre de usuario es obligatorio.';
    if (modo === 'nuevo' && /\s/.test(datos.nombreUsuario.trim())) return 'El nombre de usuario no puede tener espacios.';
    if (modo !== 'contrasena' && !datos.nombreCompleto.trim()) return 'El nombre completo es obligatorio.';
    if (modo !== 'editar' && !cumplePolitica(datos.contrasenaTemporal)) return 'La contraseña temporal no cumple la política.';
    return null;
  };

  const guardar = async (e) => {
    e.preventDefault();
    const problema = validar();
    if (problema) {
      setError(problema);
      return;
    }
    setError('');
    setGuardando(true);
    try {
      let resultado;
      if (modo === 'nuevo') {
        resultado = await crearUsuario({
          nombreUsuario: datos.nombreUsuario.trim(),
          nombreCompleto: datos.nombreCompleto.trim(),
          rol: datos.rol,
          contrasenaTemporal: datos.contrasenaTemporal,
        });
      } else if (modo === 'editar') {
        resultado = await actualizarUsuario(usuario.id, { nombreCompleto: datos.nombreCompleto.trim(), rol: datos.rol });
      } else {
        resultado = await restablecerContrasena(usuario.id, datos.contrasenaTemporal);
      }
      // Al crear o restablecer, se muestra la contraseña temporal una sola vez para dársela al usuario.
      onGuardado(resultado, modo === 'editar' ? null : datos.contrasenaTemporal);
    } catch (err) {
      setError(err.message);
    } finally {
      setGuardando(false);
    }
  };

  const titulo = { nuevo: 'Nuevo usuario', editar: `Editar ${usuario?.nombreCompleto}`, contrasena: `Restablecer contraseña de ${usuario?.nombreCompleto}` }[modo];

  return (
    <>
      <div className="modal d-block" tabIndex="-1" role="dialog" aria-modal="true">
        <div className="modal-dialog modal-dialog-centered">
          <form className="modal-content" onSubmit={guardar} noValidate>
            <div className="modal-header">
              <h2 className="modal-title h5">{titulo}</h2>
              <button type="button" className="btn-close" aria-label="Cerrar" onClick={onCerrar} />
            </div>
            <div className="modal-body">
              {error && <div className="alert alert-danger py-2">{error}</div>}
              <div className="row g-3">
                {modo !== 'contrasena' && (
                  <>
                    <div className="col-6">
                      <label htmlFor="nombreUsuario" className="form-label small fw-semibold">Usuario</label>
                      <input
                        id="nombreUsuario"
                        className="form-control"
                        value={datos.nombreUsuario}
                        onChange={(e) => cambiar('nombreUsuario')(e.target.value)}
                        disabled={modo === 'editar'}
                        autoComplete="off"
                      />
                    </div>
                    <div className="col-6">
                      <label htmlFor="rol" className="form-label small fw-semibold">Rol</label>
                      <select id="rol" className="form-select" value={datos.rol} onChange={(e) => cambiar('rol')(e.target.value)}>
                        <option value="Cajero">Cajero</option>
                        <option value="Administrador">Administrador</option>
                      </select>
                    </div>
                    <div className="col-12">
                      <label htmlFor="nombreCompleto" className="form-label small fw-semibold">Nombre completo</label>
                      <input id="nombreCompleto" className="form-control" value={datos.nombreCompleto} onChange={(e) => cambiar('nombreCompleto')(e.target.value)} />
                    </div>
                  </>
                )}
                {modo !== 'editar' && (
                  <div className="col-12">
                    <CampoContrasenaTemporal valor={datos.contrasenaTemporal} onCambiar={cambiar('contrasenaTemporal')} />
                  </div>
                )}
              </div>
            </div>
            <div className="modal-footer">
              <button type="button" className="btn btn-outline-secondary" onClick={onCerrar}>Cancelar</button>
              <button type="submit" className="btn btn-rancho" disabled={guardando}>
                {guardando ? 'Guardando…' : 'Guardar'}
              </button>
            </div>
          </form>
        </div>
      </div>
      <div className="modal-backdrop show" />
    </>
  );
}
