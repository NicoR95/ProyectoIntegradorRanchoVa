import { createContext, useCallback, useContext, useEffect, useRef, useState } from 'react';
import { api, ErrorApi } from '../api/cliente';
import { borrarSesion, EVENTO_SESION_VENCIDA, guardarSesion, leerSesion } from './sesionGuardada';

const AuthContext = createContext(null);

const MENSAJE_SESION_VENCIDA = 'Tu sesión venció. Volvé a iniciar sesión.';

export function AuthProvider({ children }) {
  // cargando | anonimo | nuevaContrasena | autenticado
  const [estado, setEstado] = useState('cargando');
  const [perfil, setPerfil] = useState(null);
  // Mensaje para la pantalla de ingreso (por ejemplo, sesión vencida).
  const [aviso, setAviso] = useState('');
  // Flujo 2b: usuario y contraseña temporal quedan solo en memoria hasta elegir la nueva; nunca se guardan.
  const primerIngreso = useRef(null);

  const finalizarSesion = useCallback((mensaje = '') => {
    borrarSesion();
    primerIngreso.current = null;
    setPerfil(null);
    setAviso(mensaje);
    setEstado('anonimo');
  }, []);

  const abrirSesion = useCallback((resultado) => {
    guardarSesion(resultado.token, resultado.expiraEn);
    setPerfil(resultado.perfil);
    setAviso('');
    setEstado('autenticado');
  }, []);

  // Al abrir la aplicación retoma la sesión si sigue vigente; la API confirma que el usuario está activo.
  useEffect(() => {
    if (!leerSesion()) {
      setEstado('anonimo');
      return;
    }
    api
      .get('/api/sesion')
      .then((datos) => {
        setPerfil(datos);
        setEstado('autenticado');
      })
      .catch((error) => {
        // El 401 ya lo atendió el aviso de sesión vencida (ver efecto siguiente).
        if (error instanceof ErrorApi && error.estado === 401) return;
        finalizarSesion(error.message);
      });
  }, [finalizarSesion]);

  // CP-18: si la API rechaza el token (venció o el usuario fue desactivado), vuelve a la pantalla de ingreso.
  useEffect(() => {
    const manejar = () => finalizarSesion(MENSAJE_SESION_VENCIDA);
    window.addEventListener(EVENTO_SESION_VENCIDA, manejar);
    return () => window.removeEventListener(EVENTO_SESION_VENCIDA, manejar);
  }, [finalizarSesion]);

  // Cierra la sesión justo cuando vence el token, aunque no se haga ninguna llamada.
  useEffect(() => {
    if (estado !== 'autenticado') return undefined;
    const sesion = leerSesion();
    if (!sesion) return undefined;
    const restante = new Date(sesion.expiraEn).getTime() - Date.now();
    const temporizador = setTimeout(() => finalizarSesion(MENSAJE_SESION_VENCIDA), Math.max(restante, 0));
    return () => clearTimeout(temporizador);
  }, [estado, finalizarSesion]);

  const iniciarSesion = useCallback(
    async (usuario, contrasena) => {
      const resultado = await api.post('/api/auth/login', { nombreUsuario: usuario.trim(), contrasena });
      if (resultado.debeCambiarContrasena) {
        primerIngreso.current = { nombreUsuario: usuario.trim(), contrasenaTemporal: contrasena };
        setEstado('nuevaContrasena'); // CU-01, flujo 2b
        return 'nuevaContrasena';
      }
      abrirSesion(resultado);
      return 'listo';
    },
    [abrirSesion],
  );

  const confirmarNuevaContrasena = useCallback(
    async (nueva) => {
      if (!primerIngreso.current) {
        finalizarSesion();
        throw new Error('Volvé a ingresar con tu contraseña temporal.');
      }
      const resultado = await api.post('/api/auth/nueva-contrasena', {
        ...primerIngreso.current,
        contrasenaNueva: nueva,
      });
      primerIngreso.current = null;
      abrirSesion(resultado);
      return 'listo';
    },
    [abrirSesion, finalizarSesion],
  );

  const cerrarSesion = useCallback(async () => finalizarSesion(), [finalizarSesion]);

  const valor = {
    estado,
    perfil,
    aviso,
    esAdministrador: perfil?.rol === 'Administrador',
    iniciarSesion,
    confirmarNuevaContrasena,
    cerrarSesion,
  };

  return <AuthContext.Provider value={valor}>{children}</AuthContext.Provider>;
}

export function useAuth() {
  const contexto = useContext(AuthContext);
  if (!contexto) throw new Error('useAuth debe usarse dentro de <AuthProvider>.');
  return contexto;
}
