namespace RanchoVa.Domain.Comun;

/// <summary>
/// Se lanza cuando una operación viola una regla de negocio (RN-xx).
/// La API la traduce a una respuesta 400 con el mensaje para el usuario.
/// </summary>
public class ReglaNegocioException(string mensaje) : Exception(mensaje);
