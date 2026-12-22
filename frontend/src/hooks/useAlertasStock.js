import { useCallback, useEffect, useState } from 'react';
import { listarAlertas } from '../api/stock';

const CADA_MS = 60_000;

// RF-09: la lista de alertas se mantiene al día sola (cada minuto, al volver a la pestaña y
// cuando otra pantalla avisa que cambió el stock con el evento «stock-cambiado»).
export function useAlertasStock() {
  const [alertas, setAlertas] = useState([]);
  const [error, setError] = useState('');

  const actualizar = useCallback(async () => {
    try {
      setAlertas(await listarAlertas());
      setError('');
    } catch (e) {
      setError(e.message);
    }
  }, []);

  useEffect(() => {
    actualizar();
    const temporizador = setInterval(actualizar, CADA_MS);
    const alVolver = () => document.visibilityState === 'visible' && actualizar();
    document.addEventListener('visibilitychange', alVolver);
    window.addEventListener('stock-cambiado', actualizar);
    return () => {
      clearInterval(temporizador);
      document.removeEventListener('visibilitychange', alVolver);
      window.removeEventListener('stock-cambiado', actualizar);
    };
  }, [actualizar]);

  return { alertas, error, actualizar };
}

// Las pantallas que mueven stock (venta, ingreso, merma, ajuste) llaman a esto al terminar.
export const avisarCambioDeStock = () => window.dispatchEvent(new Event('stock-cambiado'));
