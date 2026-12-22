import { useState } from 'react';
import { actualizarProducto, crearProducto } from '../api/catalogo';

const vacio = { codigo: '', nombre: '', categoriaId: '', unidad: 'Kg', precioVenta: '', stockMinimo: '0', pesoPromedioPieza: '' };

// CU-03: alta y edición de un producto. Al editar no se cambian el código ni la unidad.
export default function ModalProducto({ producto, categorias, onCerrar, onGuardado }) {
  const editando = Boolean(producto);
  const [datos, setDatos] = useState(
    editando
      ? {
          codigo: producto.codigo,
          nombre: producto.nombre,
          categoriaId: String(producto.categoriaId),
          unidad: producto.unidad,
          precioVenta: String(producto.precioVenta),
          stockMinimo: String(producto.stockMinimo),
          pesoPromedioPieza: producto.pesoPromedioPieza != null ? String(producto.pesoPromedioPieza).replace('.', ',') : '',
        }
      : vacio,
  );
  const [error, setError] = useState('');
  const [guardando, setGuardando] = useState(false);

  const cambiar = (campo) => (e) => setDatos({ ...datos, [campo]: e.target.value });

  // RN-16: peso promedio por pieza (opcional, solo productos por kg). Vacío = sin peso promedio.
  const leerPeso = () => (datos.unidad === 'Kg' && datos.pesoPromedioPieza.trim() ? Number(datos.pesoPromedioPieza.replace(',', '.')) : null);

  // Validación en pantalla; las mismas reglas se vuelven a validar en el servidor (RN-12).
  const validar = () => {
    const precio = Number(datos.precioVenta.replace(',', '.'));
    const minimo = Number(datos.stockMinimo.replace(',', '.'));
    if (!editando && !datos.codigo.trim()) return 'El código es obligatorio.';
    if (!datos.nombre.trim()) return 'El nombre es obligatorio.';
    if (!datos.categoriaId) return 'Elegí una categoría.';
    if (!(precio > 0)) return 'El precio de venta debe ser mayor a cero.';
    if (Number.isNaN(minimo) || minimo < 0) return 'El stock mínimo no puede ser negativo.';
    if (datos.unidad === 'Unidad' && !Number.isInteger(minimo)) return 'Para productos por unidad, el stock mínimo debe ser entero.';
    const peso = leerPeso();
    if (peso !== null && !(peso > 0 && peso < 30)) return 'El peso promedio por pieza debe ser mayor que 0 y menor que 30 kg.';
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
    const comun = {
      nombre: datos.nombre.trim(),
      categoriaId: Number(datos.categoriaId),
      precioVenta: Number(datos.precioVenta.replace(',', '.')),
      stockMinimo: Number(datos.stockMinimo.replace(',', '.')),
      pesoPromedioPieza: leerPeso(),
    };
    try {
      const resultado = editando
        ? await actualizarProducto(producto.id, comun)
        : await crearProducto({ ...comun, codigo: datos.codigo.trim(), unidad: datos.unidad });
      onGuardado(resultado);
    } catch (err) {
      setError(err.message);
    } finally {
      setGuardando(false);
    }
  };

  return (
    <>
      <div className="modal d-block" tabIndex="-1" role="dialog" aria-modal="true">
        <div className="modal-dialog modal-dialog-centered">
          <form className="modal-content" onSubmit={guardar} noValidate>
            <div className="modal-header">
              <h2 className="modal-title h5">{editando ? `Editar ${producto.nombre}` : 'Nuevo producto'}</h2>
              <button type="button" className="btn-close" aria-label="Cerrar" onClick={onCerrar} />
            </div>
            <div className="modal-body">
              {error && <div className="alert alert-danger py-2">{error}</div>}
              <div className="row g-3">
                <div className="col-5">
                  <label htmlFor="codigo" className="form-label small fw-semibold">Código</label>
                  <input id="codigo" className="form-control" value={datos.codigo} onChange={cambiar('codigo')} disabled={editando} />
                </div>
                <div className="col-7">
                  <label htmlFor="categoria" className="form-label small fw-semibold">Categoría</label>
                  <select id="categoria" className="form-select" value={datos.categoriaId} onChange={cambiar('categoriaId')}>
                    <option value="">Elegí…</option>
                    {categorias.map((c) => (
                      <option key={c.id} value={c.id}>{c.nombre}</option>
                    ))}
                  </select>
                </div>
                <div className="col-12">
                  <label htmlFor="nombre" className="form-label small fw-semibold">Nombre</label>
                  <input id="nombre" className="form-control" value={datos.nombre} onChange={cambiar('nombre')} />
                </div>
                <div className="col-4">
                  <label htmlFor="unidad" className="form-label small fw-semibold">Se vende por</label>
                  <select id="unidad" className="form-select" value={datos.unidad} onChange={cambiar('unidad')} disabled={editando}>
                    <option value="Kg">kg</option>
                    <option value="Unidad">unidad</option>
                  </select>
                </div>
                <div className="col-4">
                  <label htmlFor="precio" className="form-label small fw-semibold">Precio de venta ($)</label>
                  <input id="precio" inputMode="decimal" className="form-control" value={datos.precioVenta} onChange={cambiar('precioVenta')} />
                </div>
                <div className="col-4">
                  <label htmlFor="minimo" className="form-label small fw-semibold">Stock mínimo</label>
                  <input id="minimo" inputMode="decimal" className="form-control" value={datos.stockMinimo} onChange={cambiar('stockMinimo')} />
                </div>
                {datos.unidad === 'Kg' && (
                  <div className="col-12">
                    <label htmlFor="peso-pieza" className="form-label small fw-semibold">Peso promedio por pieza (kg, opcional)</label>
                    <input id="peso-pieza" inputMode="decimal" className="form-control" placeholder="Ej.: 0,180 para una banana" value={datos.pesoPromedioPieza} onChange={cambiar('pesoPromedioPieza')} />
                    <div className="form-text">Permite registrar la merma contando piezas: el sistema la pasa a kg (RN-16).</div>
                  </div>
                )}
              </div>
              {!editando && (
                <p className="text-secondary small mt-3 mb-0">
                  El producto se crea con stock 0. El stock y el costo se cargan con un ingreso de mercadería.
                </p>
              )}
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
