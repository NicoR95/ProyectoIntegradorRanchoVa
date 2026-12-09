import { useCallback, useEffect, useState } from 'react';
import { activarUsuario, desactivarUsuario, listarUsuarios } from '../api/usuarios';
import { useAuth } from '../auth/AuthContext';
import ModalUsuario from '../componentes/ModalUsuario';
import { formatoFechaHora } from '../formato';

// CU-02 Gestionar usuarios y roles (solo Administrador)
export default function Usuarios() {
  const { perfil } = useAuth();
  const [usuarios, setUsuarios] = useState([]);
  const [cargando, setCargando] = useState(true);
  const [error, setError] = useState('');
  const [modal, setModal] = useState(null); // null | { modo, usuario }
  const [aviso, setAviso] = useState(null); // contraseña temporal recién asignada

  const cargar = useCallback(async () => {
    setCargando(true);
    try {
      setUsuarios(await listarUsuarios());
      setError('');
    } catch (e) {
      setError(e.message);
    } finally {
      setCargando(false);
    }
  }, []);

  useEffect(() => {
    cargar();
  }, [cargar]);

  const cambiarEstado = async (u) => {
    if (u.activo && !window.confirm(`¿Desactivar a ${u.nombreCompleto}? No va a poder ingresar, pero se conserva su historial.`)) return;
    try {
      await (u.activo ? desactivarUsuario(u.id) : activarUsuario(u.id));
      await cargar();
    } catch (e) {
      setError(e.message); // por ejemplo, RN-11: último Administrador activo
    }
  };

  const alGuardar = async (usuario, contrasenaTemporal) => {
    setModal(null);
    if (contrasenaTemporal) setAviso({ usuario: usuario.nombreUsuario, contrasena: contrasenaTemporal });
    await cargar();
  };

  return (
    <>
      <div className="d-flex align-items-center mb-3">
        <h1 className="h4 fw-bold mb-0 me-auto">Usuarios</h1>
        <button type="button" className="btn btn-rancho" onClick={() => setModal({ modo: 'nuevo' })}>
          + Nuevo usuario
        </button>
      </div>

      {aviso && (
        <div className="alert alert-success d-flex align-items-center">
          <div className="me-auto">
            Contraseña temporal de <strong>{aviso.usuario}</strong>: <code className="fs-6">{aviso.contrasena}</code>
            <div className="small">Dásela al usuario: en su primer ingreso el sistema le pide elegir una nueva. No se vuelve a mostrar.</div>
          </div>
          <button type="button" className="btn-close" aria-label="Cerrar" onClick={() => setAviso(null)} />
        </div>
      )}
      {error && <div className="alert alert-danger">{error}</div>}

      <div className="tarjeta p-0 table-responsive">
        <table className="table align-middle mb-0">
          <thead>
            <tr>
              <th>Usuario</th>
              <th>Nombre</th>
              <th>Rol</th>
              <th>Último ingreso</th>
              <th>Estado</th>
              <th />
            </tr>
          </thead>
          <tbody>
            {!cargando && usuarios.length === 0 && (
              <tr>
                <td colSpan="6" className="text-center text-secondary py-4">No hay usuarios para mostrar.</td>
              </tr>
            )}
            {usuarios.map((u) => {
              const soyYo = u.nombreUsuario === perfil.nombreUsuario;
              return (
                <tr key={u.id} className={u.activo ? '' : 'text-secondary'}>
                  <td>
                    {u.nombreUsuario}
                    {soyYo && <span className="badge text-bg-light ms-2">vos</span>}
                  </td>
                  <td>{u.nombreCompleto}</td>
                  <td>{u.rol}</td>
                  <td>{u.debeCambiarContrasena ? <span className="text-warning-emphasis">Pendiente de primer ingreso</span> : formatoFechaHora(u.ultimoIngreso)}</td>
                  <td>
                    <span className={`badge ${u.activo ? 'text-bg-success' : 'text-bg-secondary'}`}>{u.activo ? 'Activo' : 'Inactivo'}</span>
                  </td>
                  <td className="text-end text-nowrap">
                    <button type="button" className="btn btn-sm btn-outline-secondary me-1" onClick={() => setModal({ modo: 'editar', usuario: u })}>
                      Editar
                    </button>
                    <button type="button" className="btn btn-sm btn-outline-secondary me-1" onClick={() => setModal({ modo: 'contrasena', usuario: u })}>
                      Restablecer contraseña
                    </button>
                    {!soyYo && (
                      <button type="button" className="btn btn-sm btn-outline-secondary" onClick={() => cambiarEstado(u)}>
                        {u.activo ? 'Desactivar' : 'Activar'}
                      </button>
                    )}
                  </td>
                </tr>
              );
            })}
          </tbody>
        </table>
      </div>
      <p className="text-secondary small mt-2">
        Los usuarios no se borran: se desactivan y conservan su historial. Siempre tiene que quedar al menos un Administrador activo.
      </p>

      {modal && <ModalUsuario modo={modal.modo} usuario={modal.usuario} onCerrar={() => setModal(null)} onGuardado={alGuardar} />}
    </>
  );
}
