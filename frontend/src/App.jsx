import { Navigate, Route, Routes } from 'react-router-dom';
import RutaProtegida from './componentes/RutaProtegida';
import Layout from './componentes/Layout';
import Login from './paginas/Login';
import NuevaContrasena from './paginas/NuevaContrasena';
import Inicio from './paginas/Inicio';
import Productos from './paginas/Productos';
import Usuarios from './paginas/Usuarios';
import Proveedores from './paginas/Proveedores';
import Facturas from './paginas/Facturas';
import Ingresos from './paginas/Ingresos';
import NuevoIngreso from './paginas/NuevoIngreso';
import Empaques from './paginas/Empaques';
import Venta from './paginas/Venta';
import Caja from './paginas/Caja';
import Ventas from './paginas/Ventas';
import DatosComercio from './paginas/DatosComercio';
import Mermas from './paginas/Mermas';
import Movimientos from './paginas/Movimientos';
import ListaPrecios from './paginas/ListaPrecios';
import ReporteStock from './paginas/ReporteStock';
import AlertasStock from './paginas/AlertasStock';
import Clientes from './paginas/Clientes';
import Descuentos from './paginas/Descuentos';

export default function App() {
  return (
    <Routes>
      <Route path="/login" element={<Login />} />
      <Route path="/nueva-contrasena" element={<NuevaContrasena />} />
      <Route
        element={
          <RutaProtegida>
            <Layout />
          </RutaProtegida>
        }
      >
        <Route path="/" element={<Inicio />} />
        <Route
          path="/productos"
          element={
            <RutaProtegida soloAdministrador>
              <Productos />
            </RutaProtegida>
          }
        />
        <Route
          path="/proveedores"
          element={
            <RutaProtegida soloAdministrador>
              <Proveedores />
            </RutaProtegida>
          }
        />
        <Route
          path="/facturas"
          element={
            <RutaProtegida soloAdministrador>
              <Facturas />
            </RutaProtegida>
          }
        />
        <Route
          path="/ingresos"
          element={
            <RutaProtegida>
              <Ingresos />
            </RutaProtegida>
          }
        />
        <Route
          path="/ingresos/nuevo"
          element={
            <RutaProtegida>
              <NuevoIngreso />
            </RutaProtegida>
          }
        />
        <Route
          path="/empaques"
          element={
            <RutaProtegida soloAdministrador>
              <Empaques />
            </RutaProtegida>
          }
        />
        <Route
          path="/venta"
          element={
            <RutaProtegida>
              <Venta />
            </RutaProtegida>
          }
        />
        <Route
          path="/caja"
          element={
            <RutaProtegida>
              <Caja />
            </RutaProtegida>
          }
        />
        <Route
          path="/ventas"
          element={
            <RutaProtegida>
              <Ventas />
            </RutaProtegida>
          }
        />
        <Route
          path="/clientes"
          element={
            <RutaProtegida soloAdministrador>
              <Clientes />
            </RutaProtegida>
          }
        />
        <Route
          path="/descuentos"
          element={
            <RutaProtegida soloAdministrador>
              <Descuentos />
            </RutaProtegida>
          }
        />
        <Route
          path="/reportes/stock"
          element={
            <RutaProtegida soloAdministrador>
              <ReporteStock />
            </RutaProtegida>
          }
        />
        <Route
          path="/alertas"
          element={
            <RutaProtegida>
              <AlertasStock />
            </RutaProtegida>
          }
        />
        <Route
          path="/lista-precios"
          element={
            <RutaProtegida>
              <ListaPrecios />
            </RutaProtegida>
          }
        />
        <Route
          path="/mermas"
          element={
            <RutaProtegida>
              <Mermas />
            </RutaProtegida>
          }
        />
        <Route
          path="/movimientos"
          element={
            <RutaProtegida soloAdministrador>
              <Movimientos />
            </RutaProtegida>
          }
        />
        <Route
          path="/comercio"
          element={
            <RutaProtegida soloAdministrador>
              <DatosComercio />
            </RutaProtegida>
          }
        />
        <Route
          path="/usuarios"
          element={
            <RutaProtegida soloAdministrador>
              <Usuarios />
            </RutaProtegida>
          }
        />
      </Route>
      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  );
}
