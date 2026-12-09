import { NavLink, Outlet, useNavigate } from 'react-router-dom';
import { useAuth } from '../auth/AuthContext';

// Menú según el rol (mockups del Sprint 2). Las opciones de incrementos futuros se ven deshabilitadas.
const menuMostrador = [
  { ruta: '/', texto: 'Inicio', fin: true },
  { texto: 'Nueva venta', proximamente: 'Incremento 2' },
  { texto: 'Caja', proximamente: 'Incremento 2' },
  { texto: 'Registrar merma', proximamente: 'Próximo sprint' },
  { texto: 'Alertas de stock', proximamente: 'Incremento 2' },
];

const menuGestion = [
  { ruta: '/productos', texto: 'Productos' },
  { texto: 'Ingresos de mercadería', proximamente: 'Próximo sprint' },
  { texto: 'Movimientos de stock', proximamente: 'Próximo sprint' },
  { ruta: '/proveedores', texto: 'Proveedores' },
  { ruta: '/facturas', texto: 'Facturas de proveedores' },
  { ruta: '/usuarios', texto: 'Usuarios' },
  { texto: 'Reportes', proximamente: 'Incremento 3' },
];

function ItemMenu({ item }) {
  if (item.proximamente) {
    return (
      <span className="menu-item deshabilitado" title={`Disponible en: ${item.proximamente}`}>
        {item.texto}
      </span>
    );
  }
  return (
    <NavLink to={item.ruta} end={item.fin} className={({ isActive }) => `menu-item${isActive ? ' activo' : ''}`}>
      {item.texto}
    </NavLink>
  );
}

export default function Layout() {
  const { perfil, esAdministrador, cerrarSesion } = useAuth();
  const navigate = useNavigate();

  const salir = async () => {
    await cerrarSesion();
    navigate('/login', { replace: true });
  };

  const iniciales = perfil.nombreCompleto
    .split(' ')
    .map((p) => p[0])
    .slice(0, 2)
    .join('')
    .toUpperCase();

  return (
    <div className="d-flex min-vh-100">
      <aside className="barra-lateral d-flex flex-column">
        <div className="logo">
          Rancho<span>Va!</span>
        </div>
        <div className="seccion">Mostrador</div>
        {menuMostrador.map((item) => (
          <ItemMenu key={item.texto} item={item} />
        ))}
        {esAdministrador && (
          <>
            <div className="seccion">Gestión</div>
            {menuGestion.map((item) => (
              <ItemMenu key={item.texto} item={item} />
            ))}
          </>
        )}
        <div className="mt-auto pie">Sesión: {perfil.rol}</div>
      </aside>

      <div className="flex-grow-1 d-flex flex-column fondo">
        <header className="barra-superior d-flex align-items-center justify-content-end gap-3 px-4">
          <div className="d-flex align-items-center gap-2">
            <div className="avatar">{iniciales}</div>
            <div className="lh-sm">
              <div className="fw-semibold">{perfil.nombreCompleto}</div>
              <small className="text-secondary">{perfil.rol}</small>
            </div>
          </div>
          <button type="button" className="btn btn-outline-secondary btn-sm" onClick={salir}>
            Cerrar sesión
          </button>
        </header>
        <main className="p-4 flex-grow-1">
          <Outlet />
        </main>
      </div>
    </div>
  );
}
