import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { activarProveedor, desactivarProveedor, listarProveedores } from '../api/proveedores';
import ModalProveedor from '../componentes/ModalProveedor';
import { formatoDocumento } from '../formato';

// CU-04 Gestionar proveedores (solo Administrador): empresas con RUT y productores familiares con cédula (RN-20)
export default function Proveedores() {
  const [proveedores, setProveedores] = useState([]);
  const [texto, setTexto] = useState('');
  const [verInactivos, setVerInactivos] = useState(false);
  const [cargando, setCargando] = useState(true);
  const [error, setError] = useState('');
  const [modal, setModal] = useState(null); // null | { tipo } para uno nuevo | proveedor para editar
  const [filtroTipo, setFiltroTipo] = useState('Todos');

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

  const visibles = filtroTipo === 'Todos' ? proveedores : proveedores.filter((p) => p.tipoDocumento === filtroTipo);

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
        <div className="btn-group">
          <button type="button" className="btn btn-rancho" onClick={() => setModal({ nuevo: true, tipo: 'Rut' })}>
            + Empresa (RUT)
          </button>
          <button type="button" className="btn btn-outline-success" onClick={() => setModal({ nuevo: true, tipo: 'Cedula' })}>
            + Productor (cédula)
          </button>
        </div>
      </div>

      <div className="d-flex flex-wrap gap-2 mb-3">
        <input
          className="form-control"
          style={{ maxWidth: 320 }}
          placeholder="Buscar por nombre, RUT o cédula…"
          aria-label="Buscar proveedor"
          value={texto}
          onChange={(e) => setTexto(e.target.value)}
        />
        <div className="btn-group btn-group-sm align-self-center" role="group" aria-label="Filtrar por tipo">
          {[
            ['Todos', 'Todos'],
            ['Rut', 'Empresas'],
            ['Cedula', 'Productores'],
          ].map(([valor, texto]) => (
            <button key={valor} type="button" className={`btn ${filtroTipo === valor ? 'btn-secondary' : 'btn-outline-secondary'}`} onClick={() => setFiltroTipo(valor)}>
              {texto}
            </button>
          ))}
        </div>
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
              <th>Documento</th>
              <th>Teléfono</th>
              <th>Estado</th>
              <th />
            </tr>
          </thead>
          <tbody>
            {!cargando && visibles.length === 0 && (
              <tr>
                <td colSpan="5" className="text-center text-secondary py-4">No hay proveedores para mostrar.</td>
              </tr>
            )}
            {visibles.map((p) => (
              <tr key={p.id} className={p.activo ? '' : 'text-secondary'}>
                <td>
                  {p.nombre}
                  {p.tipoDocumento === 'Cedula' && <span className="badge text-bg-light border ms-2">Productor</span>}
                </td>
                <td className="font-monospace text-nowrap">{formatoDocumento(p.tipoDocumento, p.documento)}</td>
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
      <p className="text-secondary small mt-2">
        {visibles.length} proveedores · {proveedores.filter((p) => p.tipoDocumento === 'Rut').length} empresas y {proveedores.filter((p) => p.tipoDocumento === 'Cedula').length} productores
      </p>

      {modal && (
        <ModalProveedor proveedor={modal.nuevo ? null : modal} tipoInicial={modal.nuevo ? modal.tipo : undefined} onCerrar={() => setModal(null)} onGuardado={alGuardar} />
      )}
    </>
  );
}
