using RanchoVa.Domain.Comun;

namespace RanchoVa.Domain.Entidades;

/// <summary>
/// Tipo de empaque en que se compra la mercadería en el mercado: cajón, bolsa grande, plancha, malla… (CU-24).
/// Tiene la tarifa de flete por empaque y dice si cuenta como bulto para el pago al comprador (RN-14).
/// </summary>
public class TipoEmpaque
{
    public const int LargoMaximoNombre = 40;

    public int Id { get; private set; }
    public string Nombre { get; private set; } = string.Empty;

    /// <summary>Flete por cada empaque de este tipo, en pesos.</summary>
    public decimal TarifaFlete { get; private set; }

    /// <summary>Si el comprador del mercado cobra por este empaque. En El Rancho: cajones y bolsas grandes.</summary>
    public bool CuentaComoBulto { get; private set; }

    public bool Activo { get; private set; } = true;

    private TipoEmpaque() { } // Requerido por EF Core

    public TipoEmpaque(string nombre, decimal tarifaFlete, bool cuentaComoBulto) =>
        Actualizar(nombre, tarifaFlete, cuentaComoBulto);

    /// <summary>
    /// Cambiar la tarifa no altera los ingresos ya registrados: cada línea guarda la tarifa con que se calculó (CP-68).
    /// </summary>
    public void Actualizar(string nombre, decimal tarifaFlete, bool cuentaComoBulto)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new ReglaNegocioException("El nombre del empaque es obligatorio.");
        var limpio = nombre.Trim();
        if (limpio.Length > LargoMaximoNombre)
            throw new ReglaNegocioException($"El nombre admite hasta {LargoMaximoNombre} caracteres.");
        if (tarifaFlete < 0 || decimal.Round(tarifaFlete, 2) != tarifaFlete)
            throw new ReglaNegocioException("La tarifa de flete no puede ser negativa y admite hasta 2 decimales.");

        Nombre = limpio;
        TarifaFlete = tarifaFlete;
        CuentaComoBulto = cuentaComoBulto;
    }

    public void Desactivar() => Activo = false;

    public void Activar() => Activo = true;
}

/// <summary>
/// Rango de peso esperado de un producto por peso en un tipo de empaque (RN-15).
/// Ejemplo: cajón de naranja, de 22 a 24 kg.
/// </summary>
public class RangoEmpaque
{
    public int Id { get; private set; }
    public int ProductoId { get; private set; }
    public Producto? Producto { get; private set; }
    public int TipoEmpaqueId { get; private set; }
    public TipoEmpaque? TipoEmpaque { get; private set; }
    public decimal PesoMinimo { get; private set; }
    public decimal PesoMaximo { get; private set; }

    private RangoEmpaque() { } // Requerido por EF Core

    public RangoEmpaque(Producto producto, int tipoEmpaqueId, decimal pesoMinimo, decimal pesoMaximo)
    {
        if (producto.Unidad != UnidadMedida.Kg)
            throw new ReglaNegocioException("Los rangos de peso son solo para productos que se venden por kg.");

        ProductoId = producto.Id;
        TipoEmpaqueId = tipoEmpaqueId;
        CambiarPesos(pesoMinimo, pesoMaximo);
    }

    public void CambiarPesos(decimal pesoMinimo, decimal pesoMaximo)
    {
        if (pesoMinimo <= 0)
            throw new ReglaNegocioException("El peso mínimo debe ser mayor a cero.");
        if (pesoMinimo > pesoMaximo)
            throw new ReglaNegocioException("El peso mínimo no puede ser mayor que el máximo."); // CP-67
        if (decimal.Round(pesoMinimo, 3) != pesoMinimo || decimal.Round(pesoMaximo, 3) != pesoMaximo)
            throw new ReglaNegocioException("Los pesos admiten hasta 3 decimales.");

        PesoMinimo = pesoMinimo;
        PesoMaximo = pesoMaximo;
    }

    /// <summary>Peso que se propone por empaque cuando no se pesó: el promedio del rango.</summary>
    public decimal PesoPromedio => decimal.Round((PesoMinimo + PesoMaximo) / 2, 3);

    public bool Incluye(decimal pesoPorEmpaque) => pesoPorEmpaque >= PesoMinimo && pesoPorEmpaque <= PesoMaximo;
}
