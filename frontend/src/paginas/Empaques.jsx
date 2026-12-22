import { useCallback, useEffect, useState } from 'react';
import { listarProductos } from '../api/catalogo';
import {
  activarEmpaque,
  actualizarEmpaque,
  crearEmpaque,
  desactivarEmpaque,
  eliminarRango,
  guardarRango,
  listarEmpaques,
  listarRangos,
} from '../api/empaques';
import { formatoPrecio, leerImporte } from '../formato';

const vacio = { id: null, nombre: '', tarifaFlete: '', cuentaComoBulto: false };

// Lee un peso en kg: acepta coma o punto decimal ("22,5" o "22.5").
const leerKg = (texto) => Number(String(texto).trim().replace(',', '.'));

// CU-24 Gestionar empaques y rangos de peso (solo Administrador)
export default function Empaques() {
  const [empaques, setEmpaques] = useState([]);
  const [rangos, setRangos] = useState([]);
  const [productos, setProductos] = useState([]);
  const [edicion, setEdicion] = useState(vacio);
  const [rango, setRango] = useState({ productoId: '', tipoEmpaqueId: '', pesoMinimo: '', pesoMaximo: '' });
  const [error, setError] = useState('');
  const [aviso, setAviso] = useState('');

  const cargar = useCallback(async () => {
    try {
      const [e, r] = await Promise.all([listarEmpaques({ incluirInactivos: true }), listarRangos()]);
      setEmpaques(e);
      setRangos(r);
    } catch (err) {
      setError(err.message);
    }
  }, []);

  useEffect(() => {
    cargar();
    // Solo los productos por kg tienen rango de peso (RN-15).
    listarProductos({})
      .then((lista) => setProductos(lista.filter((p) => p.unidad === 'Kg' && p.activo)))
      .catch((err) => setError(err.message));
  }, [cargar]);

  const ejecutar = async (accion, mensaje) => {
    try {
      await accion();
      setError('');
      setAviso(mensaje);
      await cargar();
      return true;
    } catch (err) {
      setAviso('');
      setError(err.message);
      return false;
    }
  };

  const guardarEmpaque = async (e) => {
    e.preventDefault();
    const tarifa = edicion.tarifaFlete === '' ? 0 : leerImporte(edicion.tarifaFlete);
    if (!edicion.nombre.trim()) return setError('El nombre del empaque es obligatorio.');
    if (Number.isNaN(tarifa) || tarifa < 0) return setError('La tarifa de flete no es válida.');
    const datos = { nombre: edicion.nombre.trim(), tarifaFlete: tarifa, cuentaComoBulto: edicion.cuentaComoBulto };
    const ok = await ejecutar(
      () => (edicion.id ? actualizarEmpaque(edicion.id, datos) : crearEmpaque(datos)),
      edicion.id ? 'Empaque actualizado. Los ingresos ya registrados no cambian.' : 'Empaque creado.',
    );
    if (ok) setEdicion(vacio);
  };

  const guardarRangoActual = async (e) => {
    e.preventDefault();
    const minimo = leerKg(rango.pesoMinimo);
    const maximo = leerKg(rango.pesoMaximo);
    if (!rango.productoId || !rango.tipoEmpaqueId) return setError('Elegí el producto y el empaque.');
    if (!(minimo > 0) || !(maximo > 0)) return setError('Ingresá el peso mínimo y el máximo en kg.');
    if (minimo > maximo) return setError('El peso mínimo no puede ser mayor que el máximo.'); // CP-67
    const ok = await ejecutar(
      () => guardarRango({ productoId: Number(rango.productoId), tipoEmpaqueId: Number(rango.tipoEmpaqueId), pesoMinimo: minimo, pesoMaximo: maximo }),
      'Rango guardado.',
    );
    if (ok) setRango({ ...rango, pesoMinimo: '', pesoMaximo: '' });
  };

  return (
    <>
      <h1 className="h4 fw-bold mb-3">Empaques y rangos de peso</h1>
      {error && <div className="alert alert-danger">{error}</div>}
      {aviso && <div className="alert alert-success py-2">{aviso}</div>}

      <div className="row g-4">
        <div className="col-lg-6">
          <div className="tarjeta p-3">
            <h2 className="h6 fw-bold">Tipos de empaque</h2>
            <p className="text-secondary small">
              El flete se cobra por empaque. El comprador del mercado cobra solo por los que cuentan como bulto (RN-14).
            </p>
            <table className="table table-sm align-middle">
              <thead>
                <tr>
                  <th>Empaque</th>
                  <th className="text-end">Flete</th>
                  <th>Bulto</th>
                  <th />
                </tr>
              </thead>
              <tbody>
                {empaques.map((t) => (
                  <tr key={t.id} className={t.activo ? '' : 'text-secondary'}>
                    <td>{t.nombre}{!t.activo && ' (inactivo)'}</td>
                    <td className="text-end">{formatoPrecio(t.tarifaFlete)}</td>
                    <td>{t.cuentaComoBulto ? 'Sí' : 'No'}</td>
                    <td className="text-end text-nowrap">
                      <button
                        type="button"
                        className="btn btn-sm btn-outline-secondary me-1"
                        onClick={() => setEdicion({ id: t.id, nombre: t.nombre, tarifaFlete: String(t.tarifaFlete).replace('.', ','), cuentaComoBulto: t.cuentaComoBulto })}
                      >
                        Editar
                      </button>
                      <button
                        type="button"
                        className="btn btn-sm btn-outline-secondary"
                        onClick={() => ejecutar(() => (t.activo ? desactivarEmpaque(t.id) : activarEmpaque(t.id)), t.activo ? 'Empaque desactivado.' : 'Empaque activado.')}
                      >
                        {t.activo ? 'Desactivar' : 'Activar'}
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>

            <form className="row g-2 align-items-end" onSubmit={guardarEmpaque} noValidate>
              <div className="col-5">
                <label htmlFor="nombreEmpaque" className="form-label small mb-1">{edicion.id ? 'Editando' : 'Nuevo empaque'}</label>
                <input id="nombreEmpaque" className="form-control form-control-sm" value={edicion.nombre} onChange={(e) => setEdicion({ ...edicion, nombre: e.target.value })} />
              </div>
              <div className="col-3">
                <label htmlFor="tarifaFlete" className="form-label small mb-1">Flete ($)</label>
                <input id="tarifaFlete" inputMode="decimal" className="form-control form-control-sm" value={edicion.tarifaFlete} onChange={(e) => setEdicion({ ...edicion, tarifaFlete: e.target.value })} />
              </div>
              <div className="col-4">
                <div className="form-check mb-1">
                  <input id="bulto" type="checkbox" className="form-check-input" checked={edicion.cuentaComoBulto} onChange={(e) => setEdicion({ ...edicion, cuentaComoBulto: e.target.checked })} />
                  <label htmlFor="bulto" className="form-check-label small">Cuenta como bulto</label>
                </div>
              </div>
              <div className="col-12 text-end">
                {edicion.id && (
                  <button type="button" className="btn btn-sm btn-outline-secondary me-2" onClick={() => setEdicion(vacio)}>Cancelar</button>
                )}
                <button type="submit" className="btn btn-sm btn-rancho">{edicion.id ? 'Guardar cambios' : 'Agregar'}</button>
              </div>
            </form>
          </div>
        </div>

        <div className="col-lg-6">
          <div className="tarjeta p-3">
            <h2 className="h6 fw-bold">Rangos de peso por producto</h2>
            <p className="text-secondary small">
              Peso esperado de cada empaque (por ejemplo, cajón de naranja de 22 a 24 kg). Al ingresar mercadería se propone el promedio y se avisa si el peso queda fuera del rango (RN-15).
            </p>
            <form className="row g-2 align-items-end mb-3" onSubmit={guardarRangoActual} noValidate>
              <div className="col-6">
                <label htmlFor="rProducto" className="form-label small mb-1">Producto</label>
                <select id="rProducto" className="form-select form-select-sm" value={rango.productoId} onChange={(e) => setRango({ ...rango, productoId: e.target.value })}>
                  <option value="">Elegí…</option>
                  {productos.map((p) => (
                    <option key={p.id} value={p.id}>{p.nombre}</option>
                  ))}
                </select>
              </div>
              <div className="col-6">
                <label htmlFor="rEmpaque" className="form-label small mb-1">Empaque</label>
                <select id="rEmpaque" className="form-select form-select-sm" value={rango.tipoEmpaqueId} onChange={(e) => setRango({ ...rango, tipoEmpaqueId: e.target.value })}>
                  <option value="">Elegí…</option>
                  {empaques.filter((t) => t.activo).map((t) => (
                    <option key={t.id} value={t.id}>{t.nombre}</option>
                  ))}
                </select>
              </div>
              <div className="col-4">
                <label htmlFor="rMin" className="form-label small mb-1">Mínimo (kg)</label>
                <input id="rMin" inputMode="decimal" className="form-control form-control-sm" value={rango.pesoMinimo} onChange={(e) => setRango({ ...rango, pesoMinimo: e.target.value })} />
              </div>
              <div className="col-4">
                <label htmlFor="rMax" className="form-label small mb-1">Máximo (kg)</label>
                <input id="rMax" inputMode="decimal" className="form-control form-control-sm" value={rango.pesoMaximo} onChange={(e) => setRango({ ...rango, pesoMaximo: e.target.value })} />
              </div>
              <div className="col-4 text-end">
                <button type="submit" className="btn btn-sm btn-rancho w-100">Guardar rango</button>
              </div>
            </form>

            <table className="table table-sm align-middle">
              <thead>
                <tr>
                  <th>Producto</th>
                  <th>Empaque</th>
                  <th className="text-end">Rango</th>
                  <th />
                </tr>
              </thead>
              <tbody>
                {rangos.length === 0 && (
                  <tr>
                    <td colSpan="4" className="text-center text-secondary py-3">Todavía no hay rangos cargados.</td>
                  </tr>
                )}
                {rangos.map((r) => (
                  <tr key={r.id}>
                    <td>{r.producto}</td>
                    <td>{r.tipoEmpaque}</td>
                    <td className="text-end">{r.pesoMinimo} a {r.pesoMaximo} kg</td>
                    <td className="text-end">
                      <button type="button" className="btn btn-sm btn-outline-secondary" onClick={() => ejecutar(() => eliminarRango(r.id), 'Rango eliminado.')}>
                        Quitar
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      </div>
    </>
  );
}
