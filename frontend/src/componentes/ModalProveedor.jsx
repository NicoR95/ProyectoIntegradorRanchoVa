import { useState } from 'react';
import { actualizarProveedor, crearProveedor } from '../api/proveedores';

// Misma regla que el servidor (Proveedor.DigitoVerificadorValido): módulo 11 con pesos 4,3,2,9,8,7,6,5,4,3,2.
function rutValido(rut) {
  const digitos = rut.replace(/[\s.-]/g, '');
  if (!/^\d{12}$/.test(digitos)) return false;
  const pesos = [4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];
  const suma = pesos.reduce((total, peso, i) => total + Number(digitos[i]) * peso, 0);
  let verificador = 11 - (suma % 11);
  if (verificador === 11) verificador = 0;
  if (verificador === 10) return false;
  return verificador === Number(digitos[11]);
}

// CU-04: alta y edición de un proveedor (nombre, RUT y teléfono).
export default function ModalProveedor({ proveedor, onCerrar, onGuardado }) {
  const editando = Boolean(proveedor);
  const [datos, setDatos] = useState({
    nombre: proveedor?.nombre ?? '',
    rut: proveedor?.rut ?? '',
    telefono: proveedor?.telefono ?? '',
  });
  const [error, setError] = useState('');
  const [guardando, setGuardando] = useState(false);

  const cambiar = (campo) => (e) => setDatos({ ...datos, [campo]: e.target.value });

  const validar = () => {
    if (!datos.nombre.trim()) return 'El nombre es obligatorio.';
    if (!rutValido(datos.rut)) return 'El RUT no es válido: tiene que tener 12 dígitos y el dígito verificador correcto.'; // CP-27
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
    const cuerpo = { nombre: datos.nombre.trim(), rut: datos.rut.trim(), telefono: datos.telefono.trim() || null };
    try {
      onGuardado(editando ? await actualizarProveedor(proveedor.id, cuerpo) : await crearProveedor(cuerpo));
    } catch (err) {
      setError(err.message); // por ejemplo, RUT repetido (409)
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
              <h2 className="modal-title h5">{editando ? `Editar ${proveedor.nombre}` : 'Nuevo proveedor'}</h2>
              <button type="button" className="btn-close" aria-label="Cerrar" onClick={onCerrar} />
            </div>
            <div className="modal-body">
              {error && <div className="alert alert-danger py-2">{error}</div>}
              <div className="row g-3">
                <div className="col-12">
                  <label htmlFor="nombre" className="form-label small fw-semibold">Nombre o razón social</label>
                  <input id="nombre" className="form-control" value={datos.nombre} onChange={cambiar('nombre')} />
                </div>
                <div className="col-7">
                  <label htmlFor="rut" className="form-label small fw-semibold">RUT</label>
                  <input id="rut" inputMode="numeric" className="form-control" placeholder="12 dígitos" value={datos.rut} onChange={cambiar('rut')} />
                </div>
                <div className="col-5">
                  <label htmlFor="telefono" className="form-label small fw-semibold">Teléfono</label>
                  <input id="telefono" inputMode="tel" className="form-control" value={datos.telefono} onChange={cambiar('telefono')} />
                </div>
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
