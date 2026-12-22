import { NavLink, Outlet, useNavigate } from 'react-router-dom';
import { useAuth } from '../auth/AuthContext';
import { useAlertasStock } from '../hooks/useAlertasStock';

// Menú según el rol (mockups del Sprint 2). Las opciones de incrementos futuros se ven deshabilitadas.
const menuMostrador = [
  { ruta: '/', texto: 'Inicio', fin: true },
  { ruta: '/venta', texto: 'Nueva venta' },
  { ruta: '/caja', texto: 'Caja' },
  { ruta: '/ventas', texto: 'Ventas' },
  { ruta: '/ingresos/nuevo', texto: 'Recibir mercadería' },
  { ruta: '/mermas', texto: 'Registrar merma' },
  { ruta: '/alertas', texto: 'Alertas de stock', contador: true },
  { ruta: '/lista-precios', texto: 'Lista de precios' },
  { texto: 'Alertas de stock', proximamente: 'Incremento 2' },
];

const menuGestion = [
  { ruta: '/productos', texto: 'Productos' },
  { ruta: '/ingresos', texto: 'Ingresos de mercadería' },
  { ruta: '/movimientos', texto: 'Stock y movimientos' },
  { ruta: '/clientes', texto: 'Clientes' },
  { ruta: '/descuentos', texto: 'Descuentos y convenios' },
  { ruta: '/proveedores', texto: 'Proveedores' },
  { ruta: '/facturas', texto: 'Facturas de proveedores' },
  { ruta: '/empaques', texto: 'Empaques y rangos' },
  { ruta: '/usuarios', texto: 'Usuarios' },
  { ruta: '/comercio', texto: 'Datos del comercio' },
  { ruta: '/reportes/stock', texto: 'Reporte de stock' },
];

function ItemMenu({ item, alertas = 0 }) {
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
      {item.contador && alertas > 0 && <span className="contador-menu" title="Productos por debajo del stock mínimo">{alertas}</span>}
    </NavLink>
  );
}

export default function Layout() {
  const { perfil, esAdministrador, cerrarSesion } = useAuth();
  const { alertas } = useAlertasStock(); // CU-12: contador siempre visible en el menú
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
          <ItemMenu key={item.texto} item={item} alertas={alertas.length} />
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
