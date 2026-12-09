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

/// <summary>Medio con el que se paga una factura de proveedor (CU-23).</summary>
public enum MedioPagoProveedor
{
    Efectivo = 1,
    Transferencia = 2
}

/// <summary>Estado de una factura de proveedor según sus pagos (RN-18). No se guarda: se calcula.</summary>
public enum EstadoFactura
{
    Pendiente = 1,
    PagoParcial = 2,
    Pagada = 3
}
