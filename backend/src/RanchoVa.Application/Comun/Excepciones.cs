namespace RanchoVa.Application.Comun;

/// <summary>El recurso pedido no existe. La API responde 404.</summary>
public class NoEncontradoException(string mensaje) : Exception(mensaje);

/// <summary>La operación choca con datos existentes (código repetido, edición simultánea). La API responde 409.</summary>
public class ConflictoException(string mensaje) : Exception(mensaje);
