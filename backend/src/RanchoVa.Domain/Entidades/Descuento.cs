using RanchoVa.Domain.Comun;

namespace RanchoVa.Domain.Entidades;

/// <summary>
/// Descuento comercial (CU-26, RN-22). Puede alcanzar a toda la compra, a una categoría o a un producto,
/// regir ciertos días de la semana y dentro de un período. En la venta, si a un producto le corresponden
/// varios descuentos, se aplica el de mayor porcentaje (no se suman).
/// </summary>
public class Descuento
{
    public const int LargoMaximoNombre = 80;
    public const int LargoMaximoCodigo = 20;

    /// <summary>Tope de cada descuento, para evitar errores de carga que dejen productos regalados.</summary>
    public const decimal PorcentajeMaximo = 50m;

    public int Id { get; private set; }
    public TipoDescuento Tipo { get; private set; }

    /// <summary>Nombre visible. En un convenio, el nombre de la empresa.</summary>
    public string Nombre { get; private set; } = string.Empty;

    public decimal Porcentaje { get; private set; }

    /// <summary>Alcance: un producto, o una categoría, o (los dos vacíos) toda la compra.</summary>
    public int? CategoriaId { get; private set; }
    public int? ProductoId { get; private set; }

    public DiasSemana Dias { get; private set; }
    public DateOnly? VigenteDesde { get; private set; }
    public DateOnly? VigenteHasta { get; private set; }

    /// <summary>Solo cupones: código que se ingresa en la caja.</summary>
    public string? Codigo { get; private set; }

    /// <summary>Solo cupones: si tiene cliente, solo lo puede usar ese cliente.</summary>
    public int? ClienteId { get; private set; }

    /// <summary>Solo cupones: cantidad de ventas en que se puede usar. Vacío = sin límite.</summary>
    public int? UsosMaximos { get; private set; }
    public int Usos { get; private set; }

    /// <summary>Solo promociones: rige únicamente si la venta tiene un cliente registrado.</summary>
    public bool SoloClientes { get; private set; }

    public bool Activo { get; private set; } = true;

    private Descuento() { } // Requerido por EF Core

    public Descuento(TipoDescuento tipo, string nombre, decimal porcentaje, int? categoriaId, int? productoId, DiasSemana dias,
        DateOnly? vigenteDesde, DateOnly? vigenteHasta, string? codigo, int? clienteId, int? usosMaximos, bool soloClientes)
    {
        if (!Enum.IsDefined(tipo))
            throw new ReglaNegocioException("Elegí el tipo de descuento.");
        Tipo = tipo;
        Actualizar(nombre, porcentaje, categoriaId, productoId, dias, vigenteDesde, vigenteHasta, codigo, clienteId, usosMaximos, soloClientes);
    }

    public void Actualizar(string nombre, decimal porcentaje, int? categoriaId, int? productoId, DiasSemana dias,
        DateOnly? vigenteDesde, DateOnly? vigenteHasta, string? codigo, int? clienteId, int? usosMaximos, bool soloClientes)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new ReglaNegocioException(Tipo == TipoDescuento.Convenio ? "Ingresá el nombre de la empresa del convenio." : "Ingresá un nombre para el descuento.");
        nombre = nombre.Trim();
        if (nombre.Length > LargoMaximoNombre)
            throw new ReglaNegocioException($"El nombre admite hasta {LargoMaximoNombre} caracteres.");
        if (porcentaje <= 0 || porcentaje > PorcentajeMaximo || decimal.Round(porcentaje, 2) != porcentaje)
            throw new ReglaNegocioException($"El porcentaje debe ser mayor que 0 y hasta {PorcentajeMaximo:0} %."); // CP-86
        if (vigenteDesde is not null && vigenteHasta is not null && vigenteDesde > vigenteHasta)
            throw new ReglaNegocioException("La fecha «desde» no puede ser posterior a «hasta».");
        if ((int)dias < 0 || (int)dias > 127)
            throw new ReglaNegocioException("Los días elegidos no son válidos.");

        string? codigoNormal = null;
        if (Tipo == TipoDescuento.Cupon)
        {
            codigoNormal = NormalizarCodigo(codigo);
            if (usosMaximos is <= 0)
                throw new ReglaNegocioException("La cantidad de usos debe ser mayor a cero, o dejala vacía para usos ilimitados.");
        }

        Nombre = nombre;
        Porcentaje = porcentaje;
        ProductoId = productoId;
        CategoriaId = productoId is null ? categoriaId : null; // si hay producto, manda el producto
        Dias = dias;
        VigenteDesde = vigenteDesde;
        VigenteHasta = vigenteHasta;
        Codigo = codigoNormal;
        ClienteId = Tipo == TipoDescuento.Cupon ? clienteId : null;
        UsosMaximos = Tipo == TipoDescuento.Cupon ? usosMaximos : null;
        SoloClientes = Tipo == TipoDescuento.Promocion && soloClientes;
    }

    /// <summary>Código del cupón en mayúsculas, solo letras, números y guiones (por ejemplo, NAVIDAD-10).</summary>
    public static string NormalizarCodigo(string? codigo)
    {
        if (string.IsNullOrWhiteSpace(codigo))
            throw new ReglaNegocioException("El cupón necesita un código.");
        var limpio = codigo.Trim().ToUpperInvariant();
        if (limpio.Length > LargoMaximoCodigo || !limpio.All(c => char.IsAsciiLetterOrDigit(c) || c == '-'))
            throw new ReglaNegocioException($"El código admite letras, números y guiones, hasta {LargoMaximoCodigo} caracteres.");
        return limpio;
    }

    public void CambiarEstado(bool activo) => Activo = activo;

    public static DiasSemana DiaDe(DateTime fecha) => fecha.DayOfWeek switch
    {
        DayOfWeek.Monday => DiasSemana.Lunes,
        DayOfWeek.Tuesday => DiasSemana.Martes,
        DayOfWeek.Wednesday => DiasSemana.Miercoles,
        DayOfWeek.Thursday => DiasSemana.Jueves,
        DayOfWeek.Friday => DiasSemana.Viernes,
        DayOfWeek.Saturday => DiasSemana.Sabado,
        _ => DiasSemana.Domingo,
    };

    /// <summary>Activo, dentro del período, en un día permitido y con usos disponibles (CP-87).</summary>
    public bool RigeEn(DateTime fecha)
    {
        var dia = DateOnly.FromDateTime(fecha);
        return Activo
            && (VigenteDesde is null || dia >= VigenteDesde)
            && (VigenteHasta is null || dia <= VigenteHasta)
            && (Dias == DiasSemana.Ninguno || Dias.HasFlag(DiaDe(fecha)))
            && (UsosMaximos is null || Usos < UsosMaximos);
    }

    public bool AlcanzaA(Producto producto) =>
        ProductoId is not null ? ProductoId == producto.Id
        : CategoriaId is null || CategoriaId == producto.CategoriaId;

    /// <summary>Se cuenta una vez por venta en la que se aplicó el cupón.</summary>
    public void RegistrarUso() => Usos++;

    /// <summary>RN-22: de los descuentos que alcanzan al producto, el de mayor porcentaje.</summary>
    public static Descuento? ElMejorPara(Producto producto, IEnumerable<Descuento> candidatos) =>
        candidatos.Where(d => d.AlcanzaA(producto))
            .OrderByDescending(d => d.Porcentaje)
            .ThenBy(d => d.Tipo) // a igual porcentaje: promoción, cupón, convenio
            .FirstOrDefault();
}
