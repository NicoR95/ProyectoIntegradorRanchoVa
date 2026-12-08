namespace RanchoVa.Domain;

/// <summary>Unidad en la que se vende un producto (RN-12).</summary>
public enum UnidadMedida
{
    Unidad = 1,
    Kg = 2
}

/// <summary>Rol del usuario. El Administrador tiene además todos los permisos del Cajero.</summary>
public enum Rol
{
    Administrador = 1,
    Cajero = 2
}
