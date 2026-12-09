import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { activarProveedor, desactivarProveedor, listarProveedores } from '../api/proveedores';
import ModalProveedor from '../componentes/ModalProveedor';
import { formatoRut } from '../formato';

// CU-04 Gestionar proveedores (solo Administrador)
export default function Proveedores() {
  const [proveedores, setProveedores] = useState([]);
  const [texto, setTexto] = useState('');
  const [verInactivos, setVerInactivos] = useState(false);
  const [cargando, setCargando] = useState(true);
  const [error, setError] = useState('');
  const [modal, setModal] = useState(null); // null | 'nuevo' | proveedor

  const cargar = useCallback(async () => {
    setCargando(true);
    try {
      setProveedores(await listarProveedores({ texto, incluirInactivos: verInactivos }));
      setError('');
    } catch (e) {
      setError(e.message);
    } finally {
      setCargando(false);
    }
  }, [texto, verInactivos]);

  useEffect(() => {
    const espera = setTimeout(cargar, 300);
    return () => clearTimeout(espera);
  }, [cargar]);

  const cambiarEstado = async (p) => {
    if (p.activo && !window.confirm(`¿Desactivar a «${p.nombre}»? No se va a ofrecer en los ingresos nuevos, pero se conservan los anteriores.`)) return;
    try {
      await (p.activo ? desactivarProveedor(p.id) : activarProveedor(p.id));
      await cargar();
    } catch (e) {
      setError(e.message);
    }
  };

  const alGuardar = async () => {
    setModal(null);
    await cargar();
  };

  return (
    <>
      <div className="d-flex align-items-center mb-3">
        <h1 className="h4 fw-bold mb-0 me-auto">Proveedores</h1>
        <button type="button" className="btn btn-rancho" onClick={() => setModal('nuevo')}>
          + Nuevo proveedor
        </button>
      </div>

      <div className="d-flex flex-wrap gap-2 mb-3">
        <input
          className="form-control"
          style={{ maxWidth: 320 }}
          placeholder="Buscar por nombre o RUT…"
          aria-label="Buscar proveedor"
          value={texto}
          onChange={(e) => setTexto(e.target.value)}
        />
        <div className="form-check form-switch align-self-center ms-2">
          <input id="verInactivos" className="form-check-input" type="checkbox" checked={verInactivos} onChange={(e) => setVerInactivos(e.target.checked)} />
          <label htmlFor="verInactivos" className="form-check-label">Mostrar inactivos</label>
        </div>
      </div>

      {error && <div className="alert alert-danger">{error}</div>}

      <div className="tarjeta p-0 table-responsive">
        <table className="table align-middle mb-0">
          <thead>
            <tr>
              <th>Proveedor</th>
              <th>RUT</th>
              <th>Teléfono</th>
              <th>Estado</th>
              <th />
            </tr>
          </thead>
          <tbody>
            {!cargando && proveedores.length === 0 && (
              <tr>
                <td colSpan="5" className="text-center text-secondary py-4">No hay proveedores para mostrar.</td>
              </tr>
            )}
            {proveedores.map((p) => (
              <tr key={p.id} className={p.activo ? '' : 'text-secondary'}>
                <td>{p.nombre}</td>
                <td className="font-monospace">{formatoRut(p.rut)}</td>
                <td>{p.telefono ?? '—'}</td>
                <td>
                  <span className={`badge ${p.activo ? 'text-bg-success' : 'text-bg-secondary'}`}>{p.activo ? 'Activo' : 'Inactivo'}</span>
                </td>
                <td className="text-end text-nowrap">
                  <Link to={`/facturas?proveedorId=${p.id}`} className="btn btn-sm btn-outline-secondary me-1">
                    Facturas
                  </Link>
                  <button type="button" className="btn btn-sm btn-outline-secondary me-1" onClick={() => setModal(p)}>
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
      <p className="text-secondary small mt-2">{proveedores.length} proveedores</p>

      {modal && <ModalProveedor proveedor={modal === 'nuevo' ? null : modal} onCerrar={() => setModal(null)} onGuardado={alGuardar} />}
    </>
  );
}
