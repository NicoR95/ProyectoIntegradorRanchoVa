import { useMemo, useRef, useState } from 'react';

// Buscador con sugerencias: escribiendo las primeras letras aparecen las coincidencias, y con Enter
// se elige la única coincidencia o la que tiene exactamente ese código (lo que manda el lector de códigos de barras).
export default function Buscador({ items, textoDe, detalleDe, codigoDe, onElegir, placeholder, id, autoFocus, maximo = 8, tamano = '' }) {
  const [texto, setTexto] = useState('');
  const [marcado, setMarcado] = useState(0);
  const [abierto, setAbierto] = useState(false);
  const campo = useRef(null);

  const coincidencias = useMemo(() => {
    const t = texto.trim().toLowerCase();
    if (!t) return [];
    return items
      .filter((i) => textoDe(i).toLowerCase().includes(t) || (codigoDe && String(codigoDe(i) ?? '').toLowerCase().includes(t)))
      .sort((a, b) => Number(!textoDe(a).toLowerCase().startsWith(t)) - Number(!textoDe(b).toLowerCase().startsWith(t)))
      .slice(0, maximo);
  }, [items, texto, textoDe, codigoDe, maximo]);

  const elegir = (item) => {
    onElegir(item);
    setTexto('');
    setAbierto(false);
    setMarcado(0);
    campo.current?.focus();
  };

  const alTeclear = (e) => {
    if (e.key === 'ArrowDown') {
      e.preventDefault();
      setMarcado((m) => Math.min(m + 1, coincidencias.length - 1));
    } else if (e.key === 'ArrowUp') {
      e.preventDefault();
      setMarcado((m) => Math.max(m - 1, 0));
    } else if (e.key === 'Escape') {
      setAbierto(false);
    } else if (e.key === 'Enter') {
      e.preventDefault();
      const t = texto.trim().toLowerCase();
      if (!t) return;
      const exacto = codigoDe && items.find((i) => String(codigoDe(i) ?? '').toLowerCase() === t);
      const elegido = exacto ?? coincidencias[marcado];
      if (elegido) elegir(elegido);
    }
  };

  return (
    <div className="position-relative">
      <input
        id={id}
        ref={campo}
        className={`form-control ${tamano}`}
        placeholder={placeholder}
        autoComplete="off"
        autoFocus={autoFocus}
        value={texto}
        onChange={(e) => {
          setTexto(e.target.value);
          setMarcado(0);
          setAbierto(true);
        }}
        onFocus={() => setAbierto(true)}
        onBlur={() => setTimeout(() => setAbierto(false), 150)}
        onKeyDown={alTeclear}
        role="combobox"
        aria-expanded={abierto && coincidencias.length > 0}
        aria-autocomplete="list"
      />
      {abierto && texto.trim() && (
        <div className="list-group position-absolute start-0 end-0 shadow-sm" style={{ zIndex: 20 }} role="listbox">
          {coincidencias.length === 0 && <div className="list-group-item small text-secondary">Sin coincidencias.</div>}
          {coincidencias.map((i, n) => (
            <button
              key={n}
              type="button"
              role="option"
              aria-selected={n === marcado}
              className={`list-group-item list-group-item-action d-flex align-items-center ${n === marcado ? 'active' : ''}`}
              onMouseDown={(e) => e.preventDefault()}
              onClick={() => elegir(i)}
            >
              <span className="me-auto">{textoDe(i)}</span>
              {detalleDe && <small className={n === marcado ? '' : 'text-secondary'}>{detalleDe(i)}</small>}
            </button>
          ))}
        </div>
      )}
    </div>
  );
}
