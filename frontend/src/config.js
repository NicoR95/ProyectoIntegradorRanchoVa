import { Amplify } from 'aws-amplify';

export const config = {
  apiUrl: import.meta.env.VITE_API_URL ?? 'http://localhost:5080',
  userPoolId: import.meta.env.VITE_COGNITO_USER_POOL_ID,
  userPoolClientId: import.meta.env.VITE_COGNITO_CLIENT_ID,
};

// CU-01: el inicio de sesión lo resuelve Amazon Cognito a través de AWS Amplify.
export function configurarAmplify() {
  if (!config.userPoolId || !config.userPoolClientId) {
    console.error('Faltan VITE_COGNITO_USER_POOL_ID y VITE_COGNITO_CLIENT_ID en el archivo .env');
  }
  Amplify.configure({
    Auth: {
      Cognito: {
        userPoolId: config.userPoolId,
        userPoolClientId: config.userPoolClientId,
        loginWith: { username: true },
      },
    },
  });
}

// Política de contraseñas: debe coincidir con la configurada en el grupo de usuarios de Cognito.
export const politicaContrasena = [
  { id: 'largo', texto: 'Al menos 8 caracteres', cumple: (c) => c.length >= 8 },
  { id: 'numero', texto: 'Incluye un número', cumple: (c) => /\d/.test(c) },
];
