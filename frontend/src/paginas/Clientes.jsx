import { useCallback, useEffect, useState } from 'react';
import { actualizarCliente, cambiarEstadoCliente, crearClienteCompleto, listarClientes } from '../api/clientes';
import { listarDescuentos } from '../api/descuentos';
import { formatoFecha } from '../formato';

const vacio = { cedula: '', nombre: '', apellido: '', telefono: '', email: '', fechaNacimiento: '', convenioId: '' };

// CU-13 Gestionar clientes (Administrador): datos de contacto y convenio con empresas (RN-22).
export default function Clientes() {
  const [clientes, setClientes] = useState([]);
  const [convenios, setConvenios] = useState([]);
  const [texto, setTexto] = useState('');
  const [inactivos, setInactivos] = useState(false);
  const [modal, setModal] = useState(null); // null | 'nuevo' | cliente
  const [error, setError] = useState('');
  const [cargando, setCargando] = useState(true);

  const cargar = useCallback(async () => {
    setCargando(true);
    try {
      setClientes(await listarClientes({ texto: texto.trim() || undefined, incluirInactivos: inactivos }));
      setError('');
    } catch (e) {
      setError(e.message);
    } finally {
      setCargando(false);
    }
  }, [texto, inactivos]);

  useEffect(() => {
    const espera = setTimeout(cargar, 250);
    return () => clearTimeout(espera);
  }, [cargar]);

  useEffect(() => {
    listarDescuentos('Convenio').then(setConvenios).catch(() => setConvenios([]));
  }, []);

  const cambiarEstado = async (c) => {
    try {
      await cambiarEstadoCliente(c.id, !c.activo);
      cargar();
    } catch (e) {
      setError(e.message);
    }
  };

  const conConvenio = clientes.filter((c) => c.convenioId).length;

  return (
    <>
      <div className="d-flex flex-wrap align-items-center gap-2 mb-3">
        <h1 className="h4 fw-bold mb-0 me-auto">Clientes</h1>
        <button type="button" className="btn btn-rancho" onClick={() => setModal('nuevo')}>+ Nuevo cliente</button>
      </div>

      <div className="d-flex flex-wrap gap-2 mb-3">
        <input className="form-control" style={{ maxWidth: 360 }} placeholder="Buscar por nombre, apellido o cédula…" value={texto} onChange={(e) => setTexto(e.target.value)} aria-label="Buscar clientes" />
        <div className="form-check form-switch align-self-center ms-2">
          <input id="inactivos" type="checkbox" className="form-check-input" checked={inactivos} onChange={(e) => setInactivos(e.target.checked)} />
          <label htmlFor="inactivos" className="form-check-label small">Ver desactivados</label>
        </div>
      </div>

      {error && <div className="alert alert-danger py-2">{error}</div>}

      <div className="tarjeta p-0 table-responsive">
        <table className="table align-middle mb-0">
          <thead>
            <tr>
              <th>Cliente</th>
              <th>Cédula</th>
              <th>Contacto</th>
              <th>Convenio</th>
              <th>Cumpleaños</th>
              <th />
            </tr>
          </thead>
          <tbody>
            {!cargando && clientes.length === 0 && (
              <tr>
                <td colSpan="6" className="text-center text-secondary py-4">No hay clientes para mostrar.</td>
              </tr>
            )}
            {clientes.map((c) => (
              <tr key={c.id} className={c.activo ? '' : 'text-secondary'}>
                <td className="fw-semibold">
                  {c.apellido}, {c.nombre}
                  {!c.activo && <span className="badge text-bg-light border ms-2">Desactivado</span>}
                </td>
                <td className="font-monospace">{formatoCedula(c.cedula)}</td>
                <td className="small">
                  {c.telefono ?? ''}
                  {c.telefono && c.email && <br />}
                  {c.email ?? ''}
                  {!c.telefono && !c.email && '—'}
                </td>
                <td>{c.convenio ? <span className="badge text-bg-success">{c.convenio} · {Number(c.convenioPorcentaje)} %</span> : '—'}</td>
                <td className="small">{c.fechaNacimiento ? formatoFecha(c.fechaNacimiento).slice(0, 5) : '—'}</td>
                <td className="text-end text-nowrap">
                  <button type="button" className="btn btn-sm btn-outline-secondary me-1" onClick={() => setModal(c)}>Editar</button>
                  <button type="button" className="btn btn-sm btn-outline-secondary" onClick={() => cambiarEstado(c)}>{c.activo ? 'Desactivar' : 'Activar'}</button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <p className="text-secondary small mt-2">{clientes.length} clientes · {conConvenio} con convenio</p>

      {modal && (
        <ModalCliente
          cliente={modal === 'nuevo' ? null : modal}
          convenios={convenios}
          onCerrar={() => setModal(null)}
          onGuardado={() => {
            setModal(null);
            cargar();
          }}
        />
      )}
    </>
  );
}

const formatoCedula = (ci) => (ci && ci.length === 8 ? `${Number(ci.slice(0, 7)).toLocaleString('es-UY')}-${ci.slice(7)}` : ci);

function ModalCliente({ cliente, convenios, onCerrar, onGuardado }) {
  const editando = Boolean(cliente);
  const [datos, setDatos] = useState(
    editando
      ? {
          cedula: cliente.cedula,
          nombre: cliente.nombre,
          apellido: cliente.apellido,
          telefono: cliente.telefono ?? '',
          email: cliente.email ?? '',
          fechaNacimiento: cliente.fechaNacimiento ?? '',
          convenioId: cliente.convenioId ? String(cliente.convenioId) : '',
        }
      : vacio,
  );
  const [error, setError] = useState('');
  const [guardando, setGuardando] = useState(false);
  const cambiar = (campo) => (e) => setDatos({ ...datos, [campo]: e.target.value });

  const guardar = async (e) => {
    e.preventDefault();
    if (!editando && !datos.cedula.trim()) return setError('La cédula es obligatoria.');
    if (!datos.nombre.trim() || !datos.apellido.trim()) return setError('Nombre y apellido son obligatorios.');
    setGuardando(true);
    setError('');
    const comun = {
      nombre: datos.nombre.trim(),
      apellido: datos.apellido.trim(),
      telefono: datos.telefono.trim() || null,
      email: datos.email.trim() || null,
      fechaNacimiento: datos.fechaNacimiento || null,
      convenioId: datos.convenioId ? Number(datos.convenioId) : null,
    };
    try {
      if (editando) await actualizarCliente(cliente.id, comun);
      else await crearClienteCompleto({ ...comun, cedula: datos.cedula.trim() });
      onGuardado();
    } catch (err) {
      setError(err.message);
      setGuardando(false);
    }
  };

  return (
    <>
      <div className="modal d-block" tabIndex="-1" role="dialog" aria-modal="true">
        <div className="modal-dialog modal-dialog-centered">
          <form className="modal-content" onSubmit={guardar} noValidate>
            <div className="modal-header">
              <h2 className="modal-title h5">{editando ? `Editar ${cliente.nombre} ${cliente.apellido}` : 'Nuevo cliente'}</h2>
              <button type="button" className="btn-close" aria-label="Cerrar" onClick={onCerrar} />
            </div>
            <div className="modal-body">
              {error && <div className="alert alert-danger py-2">{error}</div>}
              <div className="row g-3">
                <div className="col-md-5">
                  <label htmlFor="cCedula" className="form-label small fw-semibold">Cédula</label>
                  <input id="cCedula" className="form-control" placeholder="1.234.567-2" value={datos.cedula} onChange={cambiar('cedula')} disabled={editando} />
                </div>
                <div className="col-md-7">
                  <label htmlFor="cTel" className="form-label small fw-semibold">Teléfono</label>
                  <input id="cTel" inputMode="tel" className="form-control" value={datos.telefono} onChange={cambiar('telefono')} />
                </div>
                <div className="col-6">
                  <label htmlFor="cNombre" className="form-label small fw-semibold">Nombre</label>
                  <input id="cNombre" className="form-control" value={datos.nombre} onChange={cambiar('nombre')} />
                </div>
                <div className="col-6">
                  <label htmlFor="cApellido" className="form-label small fw-semibold">Apellido</label>
                  <input id="cApellido" className="form-control" value={datos.apellido} onChange={cambiar('apellido')} />
                </div>
                <div className="col-md-7">
                  <label htmlFor="cEmail" className="form-label small fw-semibold">Email (opcional)</label>
                  <input id="cEmail" type="email" className="form-control" value={datos.email} onChange={cambiar('email')} />
                </div>
                <div className="col-md-5">
                  <label htmlFor="cNac" className="form-label small fw-semibold">Fecha de nacimiento</label>
                  <input id="cNac" type="date" className="form-control" value={datos.fechaNacimiento} onChange={cambiar('fechaNacimiento')} />
                </div>
                <div className="col-12">
                  <label htmlFor="cConvenio" className="form-label small fw-semibold">Convenio con empresa</label>
                  <select id="cConvenio" className="form-select" value={datos.convenioId} onChange={cambiar('convenioId')}>
                    <option value="">Sin convenio</option>
                    {convenios
                      .filter((v) => v.activo || String(v.id) === datos.convenioId)
                      .map((v) => (
                        <option key={v.id} value={v.id}>
                          {v.nombre} · {Number(v.porcentaje)} %
                        </option>
                      ))}
                  </select>
                  <div className="form-text">Los convenios se crean en Descuentos → Convenios.</div>
                </div>
              </div>
            </div>
            <div className="modal-footer">
              <button type="button" className="btn btn-outline-secondary" onClick={onCerrar}>Cancelar</button>
              <button type="submit" className="btn btn-rancho" disabled={guardando}>{guardando ? 'Guardando…' : 'Guardar'}</button>
            </div>
          </form>
        </div>
      </div>
      <div className="modal-backdrop show" />
    </>
  );
}
