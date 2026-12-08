namespace RanchoVa.Application.Comun;

/// <summary>El recurso pedido no existe. La API responde 404.</summary>
public class NoEncontradoException(string mensaje) : Exception(mensaje);

/// <summary>La operación choca con datos existentes (código repetido, edición simultánea). La API responde 409.</summary>
public class ConflictoException(string mensaje) : Exception(mensaje);

/// <summary>Usuario o contraseña incorrectos (CU-01, flujo 2a). La API responde 401 con un mensaje genérico.</summary>
public class CredencialesInvalidasException(string mensaje) : Exception(mensaje);

/// <summary>Las credenciales son correctas pero el usuario no puede ingresar, por ejemplo porque está desactivado (CU-01, flujo 3a). La API responde 403.</summary>
public class AccesoDenegadoException(string mensaje) : Exception(mensaje);
