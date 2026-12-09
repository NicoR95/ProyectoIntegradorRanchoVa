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
