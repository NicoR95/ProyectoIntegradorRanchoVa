import { useEffect, useRef } from 'react';
import { createPortal } from 'react-dom';
import { formatoFechaHora, formatoRut } from '../formato';

const textoMedio = { Efectivo: 'Efectivo', Debito: 'Débito (POS)', Transferencia: 'Transferencia' };

// Montos del ticket sin el signo "$ " para que entren en 72 mm: 1.234,50
const pesos = new Intl.NumberFormat('es-UY', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
const kilos = new Intl.NumberFormat('es-UY', { minimumFractionDigits: 3, maximumFractionDigits: 3 });
const cantidad = (l) => (l.unidad === 'Kg' ? `${kilos.format(l.cantidad)} kg` : `${l.cantidad}`);

/**
 * Comprobante interno de venta de 80 mm (RN-19): datos del comercio, número de venta, líneas,
 * total, medio de pago y la leyenda «No válido como factura».
 */
export function Ticket({ comprobante, reimpresion = false }) {
  const { comercio, venta } = comprobante;
  return (
    <div className="ticket">
      <div className="centro grande">{comercio.nombreFantasia}</div>
      <div className="centro">{comercio.razonSocial}</div>
      <div className="centro">RUT {formatoRut(comercio.rut)}</div>
      <div className="centro">{comercio.direccion}</div>
      <div className="centro">Tel. {comercio.telefono}</div>
      <hr />
      <div className="centro fw-bold">COMPROBANTE INTERNO</div>
      <div className="centro fw-bold">NO VÁLIDO COMO FACTURA</div>
      {reimpresion && <div className="centro">*** REIMPRESIÓN ***</div>}
      <hr />
      <div>Venta N.º {String(venta.numero).padStart(6, '0')}</div>
      <div>{formatoFechaHora(venta.fecha)}</div>
      <div>Cajero: {venta.cajero}</div>
      <div>Cliente: {venta.cliente ? `${venta.cliente} (CI ${venta.clienteCedula})` : 'Consumidor final'}</div>
      <hr />
      <table>
        <tbody>
          {venta.lineas.map((l, i) => (
            <tr key={i}>
              <td>
                {l.producto}
                <br />
                {cantidad(l)} x {pesos.format(l.precioUnitario)}
              </td>
              <td className="derecha">{pesos.format(l.importe)}</td>
            </tr>
          ))}
          {venta.lineas
            .filter((l) => l.descuento > 0)
            .map((l, i) => (
              <tr key={`d${i}`}>
                <td>
                  Desc. {l.descuentoNombre} {Number(l.porcentajeDescuento)}% ({l.producto})
                </td>
                <td className="derecha">-{pesos.format(l.descuento)}</td>
              </tr>
            ))}
        </tbody>
      </table>
      <hr />
      <table>
        <tbody>
          {venta.totalDescuentos > 0 && (
            <tr>
              <td>Ahorraste</td>
              <td className="derecha">{pesos.format(venta.totalDescuentos)}</td>
            </tr>
          )}
          <tr className="grande">
            <td>TOTAL $</td>
            <td className="derecha">{pesos.format(venta.total)}</td>
          </tr>
          <tr>
            <td>Pago</td>
            <td className="derecha">{textoMedio[venta.medio]}</td>
          </tr>
          {venta.entregado != null && (
            <>
              <tr>
                <td>Entregado</td>
                <td className="derecha">{pesos.format(venta.entregado)}</td>
              </tr>
              <tr>
                <td>Vuelto</td>
                <td className="derecha">{pesos.format(venta.vuelto)}</td>
              </tr>
            </>
          )}
        </tbody>
      </table>
      <hr />
      {comercio.mensajePie && <div className="centro">{comercio.mensajePie}</div>}
      <div className="centro">Comprobante interno – No válido como factura</div>
    </div>
  );
}

/**
 * Pone el ticket en el área de impresión y abre la impresión del navegador.
 * Con Chrome iniciado con --kiosk-printing imprime directo en la impresora predeterminada, sin preguntar.
 */
export default function ImprimirComprobante({ comprobante, reimpresion, onImpreso }) {
  // Se guarda en una referencia para que imprimir dependa solo del comprobante, no de cada redibujo de la página.
  const alTerminar = useRef(onImpreso);
  alTerminar.current = onImpreso;

  useEffect(() => {
    const espera = setTimeout(() => {
      window.print();
      alTerminar.current?.();
    }, 100); // deja que el ticket se dibuje antes de imprimir
    return () => clearTimeout(espera);
  }, [comprobante]);

  const destino = document.getElementById('area-impresion');
  return destino ? createPortal(<Ticket comprobante={comprobante} reimpresion={reimpresion} />, destino) : null;
}
