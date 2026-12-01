import { createContext, useCallback, useContext, useEffect, useState } from 'react';
import { confirmSignIn, fetchAuthSession, signIn, signOut } from 'aws-amplify/auth';
import { api, ErrorApi } from '../api/cliente';

const AuthContext = createContext(null);

// Traduce los errores de Cognito a mensajes para el usuario (CU-01, flujo 2a: mensaje genérico).
function traducirError(error) {
  switch (error?.name) {
    case 'NotAuthorizedException':
    case 'UserNotFoundException':
      return new Error('Usuario o contraseña incorrectos.');
    case 'InvalidPasswordException':
      return new Error('La contraseña no cumple la política: al menos 8 caracteres y un número.');
    case 'LimitExceededException':
    case 'TooManyRequestsException':
      return new Error('Demasiados intentos. Esperá unos minutos y volvé a probar.');
    case 'NetworkError':
      return new Error('No hay conexión a internet.');
    default:
      return error instanceof Error ? error : new Error('No se pudo iniciar sesión.');
  }
}

export function AuthProvider({ children }) {
  // cargando | anonimo | nuevaContrasena | autenticado
  const [estado, setEstado] = useState('cargando');
  const [perfil, setPerfil] = useState(null);

  // Con el token de Cognito, la API confirma que el usuario existe y está activo, y devuelve su rol.
  const cargarPerfil = useCallback(async () => {
    try {
      const datos = await api.get('/api/sesion');
      setPerfil(datos);
      setEstado('autenticado');
    } catch (error) {
      try {
        await signOut();
      } catch {
        // si no se pudo cerrar la sesión en Cognito, igual se limpia el estado local
      }
      setPerfil(null);
      setEstado('anonimo');
      if (error instanceof ErrorApi && (error.estado === 401 || error.estado === 404)) {
        throw new Error('Tu usuario está desactivado o no está registrado en RanchoVa!. Consultá al Administrador.');
      }
      throw error;
    }
  }, []);

  // Al abrir la aplicación, retoma la sesión si sigue vigente.
  useEffect(() => {
    (async () => {
      try {
        const sesion = await fetchAuthSession();
        if (sesion.tokens?.accessToken) {
          await cargarPerfil();
          return;
        }
      } catch {
        // sin sesión o sesión inválida
      }
      setEstado('anonimo');
    })();
  }, [cargarPerfil]);

  const continuar = useCallback(
    async (nextStep) => {
      switch (nextStep.signInStep) {
        case 'DONE':
          await cargarPerfil();
          return 'listo';
        case 'CONFIRM_SIGN_IN_WITH_NEW_PASSWORD_REQUIRED':
          setEstado('nuevaContrasena'); // CU-01, flujo 2b: primer ingreso
          return 'nuevaContrasena';
        default:
          throw new Error(`Paso de inicio de sesión no soportado todavía: ${nextStep.signInStep}`);
      }
    },
    [cargarPerfil],
  );

  const iniciarSesion = useCallback(
    async (usuario, contrasena) => {
      try {
        const { nextStep } = await signIn({ username: usuario.trim(), password: contrasena });
        return await continuar(nextStep);
      } catch (error) {
        if (error?.name === 'UserAlreadyAuthenticatedException') {
          await cargarPerfil();
          return 'listo';
        }
        throw traducirError(error);
      }
    },
    [continuar, cargarPerfil],
  );

  const confirmarNuevaContrasena = useCallback(
    async (nueva) => {
      try {
        const { nextStep } = await confirmSignIn({ challengeResponse: nueva });
        return await continuar(nextStep);
      } catch (error) {
        throw traducirError(error);
      }
    },
    [continuar],
  );

  const cerrarSesion = useCallback(async () => {
    await signOut();
    setPerfil(null);
    setEstado('anonimo');
  }, []);

  const valor = {
    estado,
    perfil,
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
