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

// Misma regla que el servidor (Cliente.DigitoVerificadorValido): pesos 2,9,8,7,6,3,4 y lo que falta para la decena.
function cedulaValida(cedula) {
  const digitos = cedula.replace(/[\s.-]/g, '');
  if (!/^\d{7,8}$/.test(digitos)) return false;
  const ci = digitos.padStart(8, '0');
  const pesos = [2, 9, 8, 7, 6, 3, 4];
  const suma = pesos.reduce((total, peso, i) => total + Number(ci[i]) * peso, 0);
  return (10 - (suma % 10)) % 10 === Number(ci[7]);
}

const TIPOS = {
  Rut: {
    boton: 'Empresa (RUT)',
    ayuda: 'Distribuidoras, puestos del mercado y empresas con RUT.',
    etiqueta: 'RUT',
    marcador: '12 dígitos',
    nombre: 'Nombre o razón social',
    error: 'El RUT no es válido: tiene que tener 12 dígitos y el dígito verificador correcto.', // CP-27
    valido: rutValido,
  },
  Cedula: {
    boton: 'Productor familiar (cédula)',
    ayuda: 'Productores familiares que no tienen RUT: alcanza con su cédula.',
    etiqueta: 'Cédula',
    marcador: '1.234.567-2',
    nombre: 'Nombre del productor o de la familia',
    error: 'La cédula no es válida: tiene que tener 7 u 8 dígitos y el dígito verificador correcto.', // CP-80
    valido: cedulaValida,
  },
};

// CU-04: alta y edición de un proveedor. Puede ser una empresa con RUT o un productor familiar con cédula (RN-20).
export default function ModalProveedor({ proveedor, tipoInicial = 'Rut', onCerrar, onGuardado }) {
  const editando = Boolean(proveedor);
  const [datos, setDatos] = useState({
    tipoDocumento: proveedor?.tipoDocumento ?? tipoInicial,
    nombre: proveedor?.nombre ?? '',
    documento: proveedor?.documento ?? '',
    telefono: proveedor?.telefono ?? '',
  });
  const [error, setError] = useState('');
  const [guardando, setGuardando] = useState(false);
  const tipo = TIPOS[datos.tipoDocumento];

  const cambiar = (campo) => (e) => setDatos({ ...datos, [campo]: e.target.value });

  const validar = () => {
    if (!datos.nombre.trim()) return 'El nombre es obligatorio.';
    if (!tipo.valido(datos.documento)) return tipo.error;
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
    const cuerpo = {
      nombre: datos.nombre.trim(),
      tipoDocumento: datos.tipoDocumento,
      documento: datos.documento.trim(),
      telefono: datos.telefono.trim() || null,
    };
    try {
      onGuardado(editando ? await actualizarProveedor(proveedor.id, cuerpo) : await crearProveedor(cuerpo));
    } catch (err) {
      setError(err.message); // por ejemplo, documento repetido (409)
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

              <div className="btn-group w-100 mb-1" role="group" aria-label="Tipo de proveedor">
                {Object.entries(TIPOS).map(([valor, t]) => (
                  <button
                    key={valor}
                    type="button"
                    className={`btn ${datos.tipoDocumento === valor ? 'btn-rancho' : 'btn-outline-secondary'}`}
                    aria-pressed={datos.tipoDocumento === valor}
                    onClick={() => {
                      setDatos({ ...datos, tipoDocumento: valor, documento: valor === datos.tipoDocumento ? datos.documento : '' });
                      setError('');
                    }}
                  >
                    {t.boton}
                  </button>
                ))}
              </div>
              <div className="small text-secondary mb-3">{tipo.ayuda}</div>

              <div className="row g-3">
                <div className="col-12">
                  <label htmlFor="nombre" className="form-label small fw-semibold">{tipo.nombre}</label>
                  <input id="nombre" className="form-control" value={datos.nombre} onChange={cambiar('nombre')} />
                </div>
                <div className="col-7">
                  <label htmlFor="documento" className="form-label small fw-semibold">{tipo.etiqueta}</label>
                  <input id="documento" inputMode="numeric" className="form-control" placeholder={tipo.marcador} value={datos.documento} onChange={cambiar('documento')} />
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
