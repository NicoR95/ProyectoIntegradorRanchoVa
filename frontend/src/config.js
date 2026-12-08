export const config = {
  apiUrl: import.meta.env.VITE_API_URL ?? 'http://localhost:5080',
};

// Política de contraseñas: debe coincidir con la del servidor (RanchoVa.Domain/Comun/PoliticaContrasena.cs).
export const politicaContrasena = [
  { id: 'largo', texto: 'Al menos 8 caracteres', cumple: (c) => c.length >= 8 },
  { id: 'numero', texto: 'Incluye un número', cumple: (c) => /\d/.test(c) },
];
