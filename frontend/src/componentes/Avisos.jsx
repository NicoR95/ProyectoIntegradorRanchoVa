import { useCallback, useEffect, useState } from 'react';
import { archivarAviso, completarAviso, crearAviso, fijarAviso, listarAvisos, reabrirAviso } from '../api/avisos';
import { formatoFecha, formatoFechaHora } from '../formato';

const TIPOS = {
  Nota: { texto: 'Nota', color: 'secondary' },
  Tarea: { texto: 'Tarea', color: 'primary' },
  CambioPrecio: { texto: 'Precio', color: 'warning' },
  Novedad: { texto: 'Novedad', color: 'success' },
};
const FILTROS = [
  ['todos', 'Todo'],
  ['Tarea', 'Tareas'],
  ['CambioPrecio', 'Precios'],
  ['Novedad', 'Novedades'],
  ['Nota', 'Notas'],
];
const hoyISO = () => {
  const d = new Date();
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
};

// RF-16 Canal interno: notificaciones para el mostrador. El Administrador publica; todos marcan las tareas.
export default function Avisos({ puedeGestionar, titulo = 'Notificaciones' }) {
  const [avisos, setAvisos] = useState([]);
  const [filtro, setFiltro] = useState('todos');
  const [error, setError] = useState('');
  const [nuevo, setNuevo] = useState(null);

  const cargar = useCallback(() => listarAvisos().then(setAvisos).catch((e) => setError(e.message)), []);

  useEffect(() => {
    cargar();
    const intervalo = setInterval(cargar, 60000); // se actualiza solo cada minuto
    return () => clearInterval(intervalo);
  }, [cargar]);

  const accion = async (fn) => {
    try {
      await fn();
      setError('');
      cargar();
    } catch (e) {
      setError(e.message);
    }
  };

  const tareasPendientes = avisos.filter((a) => a.tipo === 'Tarea' && !a.completado).length;
  const visibles = filtro === 'todos' ? avisos : avisos.filter((a) => a.tipo === filtro);
  const hoy = hoyISO();

  return (
    <div className="tarjeta">
      <div className="d-flex flex-wrap align-items-center gap-2 mb-2">
        <h2 className="h6 fw-bold mb-0 me-auto">
          {titulo}
          {tareasPendientes > 0 && <span className="badge text-bg-primary ms-2">{tareasPendientes} tareas</span>}
        </h2>
        {puedeGestionar && !nuevo && (
          <button type="button" className="btn btn-sm btn-rancho" onClick={() => setNuevo({ tipo: 'Nota', titulo: '', texto: '', fijado: false, venceEl: '' })}>
            + Nuevo aviso
          </button>
        )}
      </div>

      {error && <div className="alert alert-danger py-1 small">{error}</div>}

      {nuevo && (
        <FormularioAviso
          valor={nuevo}
          onCambiar={setNuevo}
          onCancelar={() => setNuevo(null)}
          onGuardar={() =>
            accion(async () => {
              await crearAviso({ ...nuevo, texto: nuevo.texto || null, venceEl: nuevo.tipo === 'Tarea' && nuevo.venceEl ? nuevo.venceEl : null });
              setNuevo(null);
            })
          }
        />
      )}

      <div className="d-flex flex-wrap gap-1 mb-2">
        {FILTROS.map(([valor, texto]) => (
          <button key={valor} type="button" className={`btn btn-sm rounded-pill ${filtro === valor ? 'btn-secondary' : 'btn-outline-secondary'}`} onClick={() => setFiltro(valor)}>
            {texto}
          </button>
        ))}
      </div>

      {visibles.length === 0 && <p className="text-secondary small mb-0">No hay avisos.</p>}
      <ul className="list-unstyled mb-0">
        {visibles.map((a) => {
          const tipo = TIPOS[a.tipo] ?? TIPOS.Nota;
          const atrasada = a.tipo === 'Tarea' && !a.completado && a.venceEl && a.venceEl < hoy;
          return (
            <li key={a.id} className={`aviso ${a.fijado ? 'fijado' : ''} ${a.completado ? 'opacity-50' : ''}`}>
              <div className="d-flex align-items-start gap-2">
                {a.tipo === 'Tarea' && (
                  <input
                    type="checkbox"
                    className="form-check-input mt-1"
                    checked={a.completado}
                    onChange={() => accion(() => (a.completado ? reabrirAviso(a.id) : completarAviso(a.id)))}
                    aria-label={`Marcar «${a.titulo}» como hecha`}
                  />
                )}
                <div className="me-auto">
                  <div className={`fw-semibold ${a.completado ? 'text-decoration-line-through' : ''}`}>
                    {a.fijado && <span title="Fijado">📌 </span>}
                    {a.titulo}
                  </div>
                  {a.texto && <div className="small" style={{ whiteSpace: 'pre-wrap' }}>{a.texto}</div>}
                  <div className="small text-secondary">
                    <span className={`badge text-bg-${tipo.color} me-1`}>{tipo.texto}</span>
                    {formatoFechaHora(a.fecha)} · {a.autor}
                    {a.venceEl && <span className={atrasada ? 'text-danger fw-semibold' : ''}> · vence {formatoFecha(a.venceEl)}</span>}
                    {a.completado && a.completadoPor && <> · hecha por {a.completadoPor}</>}
                  </div>
                </div>
                {puedeGestionar && (
                  <div className="btn-group btn-group-sm">
                    <button type="button" className="btn btn-sm btn-outline-secondary me-1" onClick={() => accion(() => fijarAviso(a.id, !a.fijado))}>
                      {a.fijado ? 'Desfijar' : 'Fijar'}
                    </button>
                    <button type="button" className="btn btn-sm btn-outline-danger" onClick={() => accion(() => archivarAviso(a.id))}>
                      Archivar
                    </button>
                  </div>
                )}
              </div>
            </li>
          );
        })}
      </ul>
    </div>
  );
}

function FormularioAviso({ valor, onCambiar, onCancelar, onGuardar }) {
  const cambiar = (campo) => (e) => onCambiar({ ...valor, [campo]: e.target.type === 'checkbox' ? e.target.checked : e.target.value });
  return (
    <form
      className="border rounded p-2 mb-3"
      onSubmit={(e) => {
        e.preventDefault();
        if (valor.titulo.trim()) onGuardar();
      }}
    >
      <div className="d-flex flex-wrap gap-1 mb-2">
        {['Nota', 'Tarea', 'Novedad'].map((t) => (
          <button key={t} type="button" className={`btn btn-sm ${valor.tipo === t ? 'btn-rancho' : 'btn-outline-secondary'}`} onClick={() => onCambiar({ ...valor, tipo: t })}>
            {TIPOS[t].texto}
          </button>
        ))}
      </div>
      <input className="form-control form-control-sm mb-2" placeholder={valor.tipo === 'Tarea' ? 'Ej.: Repasar la exhibición de frutas' : valor.tipo === 'Novedad' ? 'Ej.: Llegó mango de temporada' : 'Ej.: Mañana abrimos a las 9'} value={valor.titulo} onChange={cambiar('titulo')} maxLength={120} aria-label="Título" autoFocus />
      <textarea className="form-control form-control-sm mb-2" rows={2} placeholder="Detalle (opcional): tips, cómo conservar, a quién avisar…" value={valor.texto} onChange={cambiar('texto')} maxLength={1000} aria-label="Detalle" />
      <div className="d-flex flex-wrap align-items-center gap-3">
        {valor.tipo === 'Tarea' && (
          <label className="small d-flex align-items-center gap-1">
            Para el
            <input type="date" className="form-control form-control-sm" value={valor.venceEl} onChange={cambiar('venceEl')} />
          </label>
        )}
        <label className="form-check small mb-0">
          <input type="checkbox" className="form-check-input" checked={valor.fijado} onChange={cambiar('fijado')} /> Fijar arriba
        </label>
        <span className="ms-auto" />
        <button type="button" className="btn btn-sm btn-outline-secondary" onClick={onCancelar}>Cancelar</button>
        <button type="submit" className="btn btn-sm btn-rancho" disabled={!valor.titulo.trim()}>Publicar</button>
      </div>
    </form>
  );
}
