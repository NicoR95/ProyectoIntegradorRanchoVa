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

    /// <summary>
    /// RN-16: peso promedio de una pieza (kg), solo para productos por peso. Permite registrar la merma
    /// contando piezas; el sistema la convierte a kg. Es una estimación.
    /// </summary>
    public decimal? PesoPromedioPieza { get; private set; }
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

    /// <summary>RN-02: el costo de referencia es el costo unitario del último ingreso (CU-05).</summary>
    public void ActualizarCostoReferencia(decimal costoUnitario)
    {
        if (costoUnitario <= 0)
            throw new ReglaNegocioException("El costo unitario debe ser mayor a cero.");

        CostoReferencia = decimal.Round(costoUnitario, 2);
    }

    /// <summary>
    /// Suma stock por un ingreso de mercadería (CU-05). Devuelve el stock resultante, que queda
    /// registrado en el movimiento de stock.
    /// </summary>
    public decimal SumarStock(decimal cantidad)
    {
        if (cantidad <= 0)
            throw new ReglaNegocioException("La cantidad a ingresar debe ser mayor a cero.");
        ValidarCantidad(cantidad);

        StockActual += cantidad;
        return StockActual;
    }

    /// <summary>
    /// Descuenta stock por una venta (CU-07). RN-01: se permite que quede negativo, porque el producto está
    /// físicamente en el mostrador; quien llama marca la venta para revisión. Devuelve el stock resultante.
    /// </summary>
    public decimal DescontarStock(decimal cantidad)
    {
        if (cantidad <= 0)
            throw new ReglaNegocioException("La cantidad debe ser mayor a cero.");
        ValidarCantidad(cantidad);

        StockActual -= cantidad;
        return StockActual;
    }

    /// <summary>RN-03: margen (%) = (precio de venta − costo de referencia) / precio de venta × 100.</summary>
    /// <summary>RN-16: define o quita el peso promedio por pieza. Solo aplica a productos por peso.</summary>
    public void DefinirPesoPromedioPieza(decimal? pesoKg)
    {
        if (pesoKg is null)
        {
            PesoPromedioPieza = null;
            return;
        }
        if (Unidad != UnidadMedida.Kg)
            throw new ReglaNegocioException("El peso promedio por pieza solo se usa en productos que se venden por kg.");
        if (pesoKg <= 0 || pesoKg > 30)
            throw new ReglaNegocioException("El peso promedio por pieza debe ser mayor que 0 y menor que 30 kg.");

        PesoPromedioPieza = decimal.Round(pesoKg.Value, DecimalesKg);
    }

    /// <summary>
    /// CU-06 Registrar merma: descuenta lo que se tiró y devuelve el movimiento. La cantidad se indica
    /// en kg o unidades, o en piezas para los productos por peso que tienen peso promedio (RN-16).
    /// Si el stock registrado no alcanza, queda negativo (la mercadería existía): se ve en la consulta.
    /// </summary>
    public MovimientoStock RegistrarMerma(decimal? cantidad, int? piezas, TurnoReposicion turno, MotivoMerma motivo,
        string? comentario, int usuarioId, DateTime fecha)
    {
        if (!Activo)
            throw new ReglaNegocioException($"«{Nombre}» está desactivado: no se registran mermas (RN-12).");
        if (!Enum.IsDefined(turno))
            throw new ReglaNegocioException("Elegí el turno de reposición.");
        if (!Enum.IsDefined(motivo))
            throw new ReglaNegocioException("Elegí el motivo de la merma (RN-09)."); // CP-32
        comentario = string.IsNullOrWhiteSpace(comentario) ? null : comentario.Trim();
        if (motivo == MotivoMerma.Otro && comentario is null)
            throw new ReglaNegocioException("Si el motivo es «Otro», escribí cuál es (RN-09)."); // CP-32

        if ((cantidad is null) == (piezas is null))
            throw new ReglaNegocioException("Indicá la cantidad o las piezas, no las dos.");

        decimal kilosOUnidades;
        if (piezas is { } n)
        {
            if (Unidad != UnidadMedida.Kg || PesoPromedioPieza is null)
                throw new ReglaNegocioException($"«{Nombre}» no tiene peso promedio por pieza: ingresá la cantidad en {(Unidad == UnidadMedida.Kg ? "kg" : "unidades")}.");
            if (n <= 0)
                throw new ReglaNegocioException("La cantidad de piezas debe ser mayor a cero.");
            kilosOUnidades = decimal.Round(n * PesoPromedioPieza.Value, DecimalesKg); // RN-16
        }
        else
        {
            kilosOUnidades = cantidad!.Value;
            if (kilosOUnidades <= 0)
                throw new ReglaNegocioException("La cantidad de la merma debe ser mayor a cero.");
            ValidarCantidad(kilosOUnidades); // CP-33
        }

        StockActual -= kilosOUnidades;
        return MovimientoStock.PorMerma(this, kilosOUnidades, StockActual, usuarioId, fecha, turno, motivo, comentario, piezas);
    }

    /// <summary>
    /// CU-18 Registrar ajuste de inventario: deja el stock en lo contado y registra la diferencia (CP-34).
    /// Si lo contado coincide con lo registrado no hay movimiento y devuelve null (CP-36).
    /// </summary>
    public MovimientoStock? AjustarStock(decimal stockContado, string? motivo, int usuarioId, DateTime fecha)
    {
        if (string.IsNullOrWhiteSpace(motivo))
            throw new ReglaNegocioException("El ajuste requiere un motivo (RN-09).");
        if (stockContado < 0)
            throw new ReglaNegocioException("El stock contado no puede ser negativo.");
        ValidarCantidad(stockContado);

        var diferencia = stockContado - StockActual;
        if (diferencia == 0)
            return null;

        StockActual = stockContado;
        return MovimientoStock.PorAjuste(this, diferencia, StockActual, usuarioId, fecha, motivo.Trim());
    }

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
