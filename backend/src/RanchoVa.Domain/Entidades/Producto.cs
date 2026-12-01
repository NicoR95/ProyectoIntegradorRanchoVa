using RanchoVa.Domain.Comun;

namespace RanchoVa.Domain.Entidades;

/// <summary>
/// Producto del catálogo (CU-03). Encapsula las reglas de cantidades (RN-12),
/// el costo de referencia (RN-02) y el cálculo del margen (RN-03).
/// </summary>
public class Producto
{
    public const int LargoMaximoCodigo = 20;
    public const int LargoMaximoNombre = 100;
    public const int DecimalesKg = 3;

    public int Id { get; private set; }
    public string Codigo { get; private set; } = string.Empty;
    public string Nombre { get; private set; } = string.Empty;
    public int CategoriaId { get; private set; }
    public Categoria? Categoria { get; private set; }
    public UnidadMedida Unidad { get; private set; }
    public decimal PrecioVenta { get; private set; }

    /// <summary>Costo unitario del último ingreso de mercadería (RN-02). Nulo hasta el primer ingreso.</summary>
    public decimal? CostoReferencia { get; private set; }

    public decimal StockActual { get; private set; }
    public decimal StockMinimo { get; private set; }
    public bool Activo { get; private set; } = true;

    /// <summary>Control de concurrencia optimista: evita que dos operaciones simultáneas dejen el stock inconsistente.</summary>
    public byte[] RowVersion { get; private set; } = [];

    private Producto() { } // Requerido por EF Core

    /// <summary>Alta de producto: queda con stock 0; el stock se carga con un ingreso (CU-05) o un ajuste (CU-18).</summary>
    public Producto(string codigo, string nombre, int categoriaId, UnidadMedida unidad, decimal precioVenta, decimal stockMinimo)
    {
        Codigo = NormalizarCodigo(codigo);
        Unidad = ValidarUnidad(unidad);
        ActualizarDatos(nombre, categoriaId, precioVenta, stockMinimo);
        StockActual = 0;
    }

    public static string NormalizarCodigo(string codigo)
    {
        if (string.IsNullOrWhiteSpace(codigo))
            throw new ReglaNegocioException("El código del producto es obligatorio.");

        var limpio = codigo.Trim().ToUpperInvariant();
        if (limpio.Length > LargoMaximoCodigo)
            throw new ReglaNegocioException($"El código admite hasta {LargoMaximoCodigo} caracteres.");

        return limpio;
    }

    public void ActualizarDatos(string nombre, int categoriaId, decimal precioVenta, decimal stockMinimo)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new ReglaNegocioException("El nombre del producto es obligatorio.");
        if (nombre.Trim().Length > LargoMaximoNombre)
            throw new ReglaNegocioException($"El nombre admite hasta {LargoMaximoNombre} caracteres.");
        if (categoriaId <= 0)
            throw new ReglaNegocioException("La categoría es obligatoria.");
        if (precioVenta <= 0)
            throw new ReglaNegocioException("El precio de venta debe ser mayor a cero.");
        if (stockMinimo < 0)
            throw new ReglaNegocioException("El stock mínimo no puede ser negativo.");

        ValidarCantidad(stockMinimo);

        Nombre = nombre.Trim();
        CategoriaId = categoriaId;
        PrecioVenta = decimal.Round(precioVenta, 2);
        StockMinimo = stockMinimo;
    }

    /// <summary>
    /// RN-12: las cantidades por unidad son enteras y las cantidades por peso admiten hasta 3 decimales.
    /// </summary>
    public void ValidarCantidad(decimal cantidad)
    {
        if (Unidad == UnidadMedida.Unidad && cantidad != decimal.Truncate(cantidad))
            throw new ReglaNegocioException("Este producto se vende por unidad: la cantidad debe ser un número entero.");

        if (Unidad == UnidadMedida.Kg && cantidad != decimal.Round(cantidad, DecimalesKg))
            throw new ReglaNegocioException($"Las cantidades en kg admiten hasta {DecimalesKg} decimales.");
    }

    /// <summary>RN-02: el costo de referencia es el costo unitario del último ingreso. Lo usará CU-05.</summary>
    public void ActualizarCostoReferencia(decimal costoUnitario)
    {
        if (costoUnitario <= 0)
            throw new ReglaNegocioException("El costo unitario debe ser mayor a cero.");

        CostoReferencia = decimal.Round(costoUnitario, 2);
    }

    /// <summary>RN-03: margen (%) = (precio de venta − costo de referencia) / precio de venta × 100.</summary>
    public decimal? CalcularMargen()
    {
        if (CostoReferencia is null || PrecioVenta == 0)
            return null;

        return decimal.Round((PrecioVenta - CostoReferencia.Value) / PrecioVenta * 100, 1);
    }

    public bool EstaBajoMinimo() => Activo && StockActual < StockMinimo;

    /// <summary>RN-12: un producto inactivo no aparece en la venta, pero se conserva en el historial.</summary>
    public void Desactivar() => Activo = false;

    public void Activar() => Activo = true;

    private static UnidadMedida ValidarUnidad(UnidadMedida unidad)
    {
        if (!Enum.IsDefined(unidad))
            throw new ReglaNegocioException("La unidad de medida debe ser «Unidad» o «Kg».");

        return unidad;
    }
}
