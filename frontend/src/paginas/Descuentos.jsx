import { useCallback, useEffect, useState } from 'react';
import { listarCategorias, listarProductos } from '../api/catalogo';
import { listarClientes } from '../api/clientes';
import { DIAS, actualizarDescuento, cambiarEstadoDescuento, crearDescuento, listarDescuentos, textoDias } from '../api/descuentos';
import Buscador from '../componentes/Buscador';
import { formatoFecha } from '../formato';

const PESTANAS = [
  ['Promocion', 'Promociones', 'Descuentos automáticos por día y por categoría o producto (por ejemplo, martes de verduras 15 %).'],
  ['Cupon', 'Cupones', 'Se aplican al ingresar el código en la caja. Pueden ser para cualquier cliente o personales.'],
  ['Convenio', 'Convenios', 'Acuerdos con empresas (gimnasios, cooperativas). Se asignan a cada cliente en Clientes.'],
];

const vacio = (tipo) => ({
  tipo,
  nombre: '',
  porcentaje: '',
  alcance: 'todo', // todo | categoria | producto
  categoriaId: '',
  productoId: '',
  dias: 0,
  vigenteDesde: '',
  vigenteHasta: '',
  codigo: '',
  clienteId: '',
  usosMaximos: '',
  soloClientes: false,
});

// CU-26 Gestionar descuentos (Administrador). RN-22: si a un producto le corresponden varios, se aplica el mayor.
export default function Descuentos() {
  const [pestana, setPestana] = useState('Promocion');
  const [descuentos, setDescuentos] = useState([]);
  const [categorias, setCategorias] = useState([]);
  const [productos, setProductos] = useState([]);
  const [clientes, setClientes] = useState([]);
  const [modal, setModal] = useState(null);
  const [error, setError] = useState('');

  const cargar = useCallback(() => listarDescuentos(pestana).then(setDescuentos).catch((e) => setError(e.message)), [pestana]);

  useEffect(() => {
    cargar();
  }, [cargar]);

  useEffect(() => {
    listarCategorias().then(setCategorias).catch(() => {});
    listarProductos({}).then((l) => setProductos(l.sort((a, b) => a.nombre.localeCompare(b.nombre)))).catch(() => {});
    listarClientes({}).then(setClientes).catch(() => {});
  }, []);

  const cambiarEstado = async (d) => {
    try {
      await cambiarEstadoDescuento(d.id, !d.activo);
      cargar();
    } catch (e) {
      setError(e.message);
    }
  };

  const alcance = (d) => (d.producto ? d.producto : d.categoria ? `Categoría ${d.categoria}` : 'Toda la compra');
  const vigencia = (d) =>
    d.vigenteDesde || d.vigenteHasta ? `${d.vigenteDesde ? formatoFecha(d.vigenteDesde) : '…'} al ${d.vigenteHasta ? formatoFecha(d.vigenteHasta) : '…'}` : 'Sin vencimiento';
  const descripcion = PESTANAS.find(([v]) => v === pestana)[2];

  return (
    <>
      <div className="d-flex flex-wrap align-items-center gap-2 mb-3">
        <h1 className="h4 fw-bold mb-0 me-auto">Descuentos y convenios</h1>
        <button type="button" className="btn btn-rancho" onClick={() => setModal(vacio(pestana))}>
          + Nuevo {pestana === 'Promocion' ? 'promoción' : pestana === 'Cupon' ? 'cupón' : 'convenio'}
        </button>
      </div>

      <ul className="nav nav-tabs mb-2">
        {PESTANAS.map(([valor, texto]) => (
          <li className="nav-item" key={valor}>
            <button type="button" className={`nav-link ${pestana === valor ? 'active fw-semibold' : ''}`} onClick={() => setPestana(valor)}>
              {texto}
            </button>
          </li>
        ))}
      </ul>
      <p className="small text-secondary">{descripcion} Si a un producto le corresponden varios descuentos, se aplica el mayor; no se suman.</p>

      {error && <div className="alert alert-danger py-2">{error}</div>}

      <div className="tarjeta p-0 table-responsive">
        <table className="table align-middle mb-0">
          <thead>
            <tr>
              <th>{pestana === 'Convenio' ? 'Empresa' : 'Nombre'}</th>
              {pestana === 'Cupon' && <th>Código</th>}
              <th className="text-end">%</th>
              <th>Alcance</th>
              <th>Días</th>
              <th>Vigencia</th>
              {pestana === 'Cupon' && <th>Usos</th>}
              <th>Estado</th>
              <th />
            </tr>
          </thead>
          <tbody>
            {descuentos.length === 0 && (
              <tr>
                <td colSpan="9" className="text-center text-secondary py-4">Todavía no hay {PESTANAS.find(([v]) => v === pestana)[1].toLowerCase()}.</td>
              </tr>
            )}
            {descuentos.map((d) => (
              <tr key={d.id} className={d.activo ? '' : 'text-secondary'}>
                <td className="fw-semibold">
                  {d.nombre}
                  {d.soloClientes && <span className="badge text-bg-light border ms-2">Solo clientes</span>}
                  {d.cliente && <div className="small text-secondary">Para {d.cliente}</div>}
                </td>
                {pestana === 'Cupon' && <td className="font-monospace">{d.codigo}</td>}
                <td className="text-end fw-semibold">{Number(d.porcentaje)} %</td>
                <td className="small">{alcance(d)}</td>
                <td className="small">{textoDias(d.dias)}</td>
                <td className="small">{vigencia(d)}</td>
                {pestana === 'Cupon' && <td className="small">{d.usosMaximos ? `${d.usos} de ${d.usosMaximos}` : `${d.usos} (sin límite)`}</td>}
                <td>
                  {!d.activo ? <span className="badge text-bg-light border">Desactivado</span> : d.rigeHoy ? <span className="badge text-bg-success">Rige hoy</span> : <span className="badge text-bg-secondary">No rige hoy</span>}
                </td>
                <td className="text-end text-nowrap">
                  <button type="button" className="btn btn-sm btn-outline-secondary me-1" onClick={() => setModal(aFormulario(d))}>Editar</button>
                  <button type="button" className="btn btn-sm btn-outline-secondary" onClick={() => cambiarEstado(d)}>{d.activo ? 'Desactivar' : 'Activar'}</button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      {modal && (
        <ModalDescuento
          valor={modal}
          categorias={categorias}
          productos={productos}
          clientes={clientes}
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

const aFormulario = (d) => ({
  id: d.id,
  tipo: d.tipo,
  nombre: d.nombre,
  porcentaje: String(d.porcentaje).replace('.', ','),
  alcance: d.productoId ? 'producto' : d.categoriaId ? 'categoria' : 'todo',
  categoriaId: d.categoriaId ? String(d.categoriaId) : '',
  productoId: d.productoId ? String(d.productoId) : '',
  dias: d.dias,
  vigenteDesde: d.vigenteDesde ?? '',
  vigenteHasta: d.vigenteHasta ?? '',
  codigo: d.codigo ?? '',
  clienteId: d.clienteId ? String(d.clienteId) : '',
  usosMaximos: d.usosMaximos ? String(d.usosMaximos) : '',
  soloClientes: d.soloClientes,
});

function ModalDescuento({ valor, categorias, productos, clientes, onCerrar, onGuardado }) {
  const [d, setD] = useState(valor);
  const [error, setError] = useState('');
  const [guardando, setGuardando] = useState(false);
  const cambiar = (campo) => (e) => setD({ ...d, [campo]: e.target.type === 'checkbox' ? e.target.checked : e.target.value });
  const producto = productos.find((p) => String(p.id) === d.productoId);
  const cliente = clientes.find((c) => String(c.id) === d.clienteId);
  const titulo = d.tipo === 'Promocion' ? 'promoción' : d.tipo === 'Cupon' ? 'cupón' : 'convenio';

  const guardar = async (e) => {
    e.preventDefault();
    const porcentaje = Number(String(d.porcentaje).replace(',', '.'));
    if (!d.nombre.trim()) return setError(d.tipo === 'Convenio' ? 'Ingresá el nombre de la empresa.' : 'Ingresá un nombre.');
    if (!(porcentaje > 0 && porcentaje <= 50)) return setError('El porcentaje debe ser mayor que 0 y hasta 50 %.');
    if (d.alcance === 'categoria' && !d.categoriaId) return setError('Elegí la categoría.');
    if (d.alcance === 'producto' && !d.productoId) return setError('Elegí el producto.');
    if (d.tipo === 'Cupon' && !d.codigo.trim()) return setError('El cupón necesita un código.');
    setGuardando(true);
    setError('');
    const cuerpo = {
      tipo: d.tipo,
      nombre: d.nombre.trim(),
      porcentaje,
      categoriaId: d.alcance === 'categoria' ? Number(d.categoriaId) : null,
      productoId: d.alcance === 'producto' ? Number(d.productoId) : null,
      dias: d.dias,
      vigenteDesde: d.vigenteDesde || null,
      vigenteHasta: d.vigenteHasta || null,
      codigo: d.tipo === 'Cupon' ? d.codigo.trim() : null,
      clienteId: d.tipo === 'Cupon' && d.clienteId ? Number(d.clienteId) : null,
      usosMaximos: d.tipo === 'Cupon' && d.usosMaximos ? Number(d.usosMaximos) : null,
      soloClientes: d.tipo === 'Promocion' && d.soloClientes,
    };
    try {
      if (d.id) await actualizarDescuento(d.id, cuerpo);
      else await crearDescuento(cuerpo);
      onGuardado();
    } catch (err) {
      setError(err.message);
      setGuardando(false);
    }
  };

  return (
    <>
      <div className="modal d-block" tabIndex="-1" role="dialog" aria-modal="true">
        <div className="modal-dialog modal-dialog-centered modal-lg">
          <form className="modal-content" onSubmit={guardar} noValidate>
            <div className="modal-header">
              <h2 className="modal-title h5">{d.id ? `Editar ${titulo}` : `Nuevo ${titulo}`}</h2>
              <button type="button" className="btn-close" aria-label="Cerrar" onClick={onCerrar} />
            </div>
            <div className="modal-body">
              {error && <div className="alert alert-danger py-2">{error}</div>}
              <div className="row g-3">
                <div className="col-md-6">
                  <label htmlFor="dNombre" className="form-label small fw-semibold">{d.tipo === 'Convenio' ? 'Empresa' : 'Nombre'}</label>
                  <input id="dNombre" className="form-control" placeholder={d.tipo === 'Convenio' ? 'Ej.: Gimnasio Vida' : d.tipo === 'Cupon' ? 'Ej.: Cupón de Navidad' : 'Ej.: Martes de verduras'} value={d.nombre} onChange={cambiar('nombre')} />
                </div>
                <div className="col-md-2">
                  <label htmlFor="dPorc" className="form-label small fw-semibold">%</label>
                  <input id="dPorc" inputMode="decimal" className="form-control" value={d.porcentaje} onChange={cambiar('porcentaje')} />
                </div>
                {d.tipo === 'Cupon' && (
                  <div className="col-md-4">
                    <label htmlFor="dCodigo" className="form-label small fw-semibold">Código</label>
                    <input id="dCodigo" className="form-control font-monospace" placeholder="NAVIDAD-10" value={d.codigo} onChange={(e) => setD({ ...d, codigo: e.target.value.toUpperCase() })} />
                  </div>
                )}
                {d.tipo === 'Promocion' && (
                  <div className="col-md-4 d-flex align-items-end">
                    <label className="form-check mb-2">
                      <input type="checkbox" className="form-check-input" checked={d.soloClientes} onChange={cambiar('soloClientes')} /> Solo para clientes registrados
                    </label>
                  </div>
                )}

                <div className="col-12">
                  <span className="form-label small fw-semibold d-block">Se aplica a</span>
                  <div className="btn-group mb-2" role="group">
                    {[
                      ['todo', 'Toda la compra'],
                      ['categoria', 'Una categoría'],
                      ['producto', 'Un producto'],
                    ].map(([v, t]) => (
                      <button key={v} type="button" className={`btn btn-sm ${d.alcance === v ? 'btn-rancho' : 'btn-outline-secondary'}`} onClick={() => setD({ ...d, alcance: v })}>
                        {t}
                      </button>
                    ))}
                  </div>
                  {d.alcance === 'categoria' && (
                    <select className="form-select" value={d.categoriaId} onChange={cambiar('categoriaId')} aria-label="Categoría">
                      <option value="">Elegí la categoría…</option>
                      {categorias.map((c) => (
                        <option key={c.id} value={c.id}>{c.nombre}</option>
                      ))}
                    </select>
                  )}
                  {d.alcance === 'producto' &&
                    (producto ? (
                      <div className="input-group">
                        <span className="form-control bg-light">{producto.nombre}</span>
                        <button type="button" className="btn btn-outline-secondary" onClick={() => setD({ ...d, productoId: '' })}>Cambiar</button>
                      </div>
                    ) : (
                      <Buscador items={productos} textoDe={(p) => p.nombre} codigoDe={(p) => p.codigo} detalleDe={(p) => p.categoria} onElegir={(p) => setD({ ...d, productoId: String(p.id) })} placeholder="Buscá el producto…" />
                    ))}
                </div>

                <div className="col-12">
                  <span className="form-label small fw-semibold d-block">Días (sin marcar = todos los días)</span>
                  <div className="btn-group flex-wrap" role="group">
                    {DIAS.map(([t, v]) => (
                      <button key={v} type="button" className={`btn btn-sm ${d.dias & v ? 'btn-rancho' : 'btn-outline-secondary'}`} onClick={() => setD({ ...d, dias: d.dias ^ v })}>
                        {t}
                      </button>
                    ))}
                  </div>
                </div>

                <div className="col-md-3">
                  <label htmlFor="dDesde" className="form-label small fw-semibold">Desde (opcional)</label>
                  <input id="dDesde" type="date" className="form-control" value={d.vigenteDesde} onChange={cambiar('vigenteDesde')} />
                </div>
                <div className="col-md-3">
                  <label htmlFor="dHasta" className="form-label small fw-semibold">Hasta (opcional)</label>
                  <input id="dHasta" type="date" className="form-control" value={d.vigenteHasta} onChange={cambiar('vigenteHasta')} />
                </div>

                {d.tipo === 'Cupon' && (
                  <>
                    <div className="col-md-2">
                      <label htmlFor="dUsos" className="form-label small fw-semibold">Usos</label>
                      <input id="dUsos" inputMode="numeric" className="form-control" placeholder="Sin límite" value={d.usosMaximos} onChange={cambiar('usosMaximos')} />
                    </div>
                    <div className="col-md-4">
                      <span className="form-label small fw-semibold d-block">Cliente (opcional)</span>
                      {cliente ? (
                        <div className="input-group">
                          <span className="form-control bg-light">{cliente.nombre} {cliente.apellido}</span>
                          <button type="button" className="btn btn-outline-secondary" onClick={() => setD({ ...d, clienteId: '' })}>Quitar</button>
                        </div>
                      ) : (
                        <Buscador items={clientes} textoDe={(c) => `${c.apellido}, ${c.nombre}`} codigoDe={(c) => c.cedula} onElegir={(c) => setD({ ...d, clienteId: String(c.id) })} placeholder="Cualquier cliente" />
                      )}
                    </div>
                  </>
                )}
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
