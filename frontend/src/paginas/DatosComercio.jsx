import { useEffect, useState } from 'react';
import { actualizarDatosComercio, obtenerDatosComercio } from '../api/ventas';
import { Ticket } from '../componentes/Comprobante';

const CAMPOS = [
  ['nombreFantasia', 'Nombre de fantasía'],
  ['razonSocial', 'Razón social'],
  ['rut', 'RUT'],
  ['direccion', 'Dirección'],
  ['telefono', 'Teléfono'],
  ['mensajePie', 'Mensaje al pie (opcional)'],
];

// Venta de ejemplo para ver cómo queda el comprobante mientras se editan los datos.
const ventaEjemplo = {
  numero: 123,
  fecha: new Date().toISOString(),
  cajero: 'Cajero de ejemplo',
  cliente: null,
  medio: 'Efectivo',
  total: 271.25,
  entregado: 500,
  vuelto: 228.75,
  lineas: [
    { producto: 'Banana', unidad: 'Kg', cantidad: 1.25, precioUnitario: 89, importe: 111.25 },
    { producto: 'Agua 2 L', unidad: 'Unidad', cantidad: 2, precioUnitario: 80, importe: 160 },
  ],
};

// CU-25 Configurar datos del comercio (solo Administrador)
export default function DatosComercio() {
  const [datos, setDatos] = useState(null);
  const [error, setError] = useState('');
  const [aviso, setAviso] = useState('');

  useEffect(() => {
    obtenerDatosComercio().then(setDatos).catch((e) => setError(e.message));
  }, []);

  const guardar = async (e) => {
    e.preventDefault();
    try {
      setDatos(await actualizarDatosComercio({ ...datos, mensajePie: datos.mensajePie?.trim() || null }));
      setError('');
      setAviso('Datos guardados. Los próximos comprobantes salen con estos datos.');
    } catch (err) {
      setAviso('');
      setError(err.message); // CP-76: RUT inválido
    }
  };

  if (!datos) return error ? <div className="alert alert-danger">{error}</div> : <p className="text-secondary">Cargando…</p>;

  return (
    <>
      <h1 className="h4 fw-bold mb-3">Datos del comercio</h1>
      <div className="row g-4">
        <div className="col-lg-6">
          <form className="tarjeta p-3" onSubmit={guardar} noValidate>
            {error && <div className="alert alert-danger py-2">{error}</div>}
            {aviso && <div className="alert alert-success py-2">{aviso}</div>}
            {CAMPOS.map(([campo, texto]) => (
              <div key={campo} className="mb-2">
                <label htmlFor={campo} className="form-label small fw-semibold">{texto}</label>
                <input id={campo} className="form-control" value={datos[campo] ?? ''} onChange={(e) => setDatos({ ...datos, [campo]: e.target.value })} />
              </div>
            ))}
            <p className="small text-secondary">
              El comprobante es interno y siempre lleva la leyenda «No válido como factura»: el comercio no está en el régimen de facturación electrónica de DGI (RN-19).
            </p>
            <button type="submit" className="btn btn-rancho">Guardar</button>
          </form>
        </div>
        <div className="col-lg-6">
          <h2 className="h6 fw-bold">Vista previa del comprobante</h2>
          <div className="border p-2 d-inline-block bg-white">
            <Ticket comprobante={{ comercio: datos, venta: ventaEjemplo }} />
          </div>
        </div>
      </div>
    </>
  );
}
