using RanchoVa.Domain.Comun;

namespace RanchoVa.Domain.Entidades;

/// <summary>
/// Cliente del comercio, identificado por su cédula (RN-10). En el Sprint 5 se usa para asociarlo a una venta
/// (alta rápida desde la caja); la gestión completa (CU-13) y el fiado (CU-20, CU-21) vienen después.
/// Se guardan solo los datos necesarios (Ley N.º 18.331 de Protección de Datos Personales).
/// </summary>
public class Cliente
{
    public const int LargoMaximoNombre = 60;
    public const int LargoMaximoTelefono = 30;
    public const int LargoMaximoEmail = 100;

    public int Id { get; private set; }

    /// <summary>Cédula de 8 dígitos (con el verificador), sin puntos ni guion. No se repite.</summary>
    public string Cedula { get; private set; } = string.Empty;

    public string Nombre { get; private set; } = string.Empty;
    public string Apellido { get; private set; } = string.Empty;
    public string? Telefono { get; private set; }
    public string? Email { get; private set; }
    public DateOnly? FechaNacimiento { get; private set; }

    /// <summary>Convenio con una empresa (gimnasio, cooperativa…) que le da descuento al cliente (RN-22).</summary>
    public int? ConvenioId { get; private set; }
    public Descuento? Convenio { get; private set; }

    public bool Activo { get; private set; } = true;
    public DateTime FechaAlta { get; private set; }

    private Cliente() { } // Requerido por EF Core

    public Cliente(string cedula, string nombre, string apellido, string? telefono)
    {
        Cedula = NormalizarCedula(cedula);
        ActualizarDatos(nombre, apellido, telefono);
        FechaAlta = DateTime.UtcNow;
    }

    public string NombreCompleto => $"{Nombre} {Apellido}";

    public void ActualizarDatos(string nombre, string apellido, string? telefono)
    {
        Nombre = Texto(nombre, "El nombre");
        Apellido = Texto(apellido, "El apellido");

        var tel = string.IsNullOrWhiteSpace(telefono) ? null : telefono.Trim();
        if (tel is not null && tel.Length > LargoMaximoTelefono)
            throw new ReglaNegocioException($"El teléfono admite hasta {LargoMaximoTelefono} caracteres.");
        Telefono = tel;
    }

    /// <summary>
    /// Quita puntos, guiones y espacios y valida la cédula uruguaya (CP-77): hasta 8 dígitos, el último es el
    /// verificador. "1.234.567-2" y "12345672" son la misma cédula. Las de 7 dígitos se completan con un 0 adelante.
    /// </summary>
    /// <summary>CU-13: datos de contacto opcionales.</summary>
    public void ActualizarContacto(string? email, DateOnly? fechaNacimiento)
    {
        var mail = string.IsNullOrWhiteSpace(email) ? null : email.Trim();
        if (mail is not null && (mail.Length > LargoMaximoEmail || !mail.Contains('@') || mail.StartsWith('@') || mail.EndsWith('@')))
            throw new ReglaNegocioException("El email no es válido.");
        if (fechaNacimiento is not null && (fechaNacimiento > DateOnly.FromDateTime(DateTime.Today) || fechaNacimiento < new DateOnly(1900, 1, 1)))
            throw new ReglaNegocioException("La fecha de nacimiento no es válida.");
        Email = mail;
        FechaNacimiento = fechaNacimiento;
    }

    /// <summary>Asigna o quita el convenio del cliente. Tiene que ser un descuento de tipo convenio.</summary>
    public void AsignarConvenio(Descuento? convenio)
    {
        if (convenio is not null && convenio.Tipo != TipoDescuento.Convenio)
            throw new ReglaNegocioException("El descuento elegido no es un convenio.");
        ConvenioId = convenio?.Id;
        Convenio = convenio;
    }

    public void CambiarEstado(bool activo) => Activo = activo;

    public static string NormalizarCedula(string? cedula)
    {
        if (string.IsNullOrWhiteSpace(cedula))
            throw new ReglaNegocioException("La cédula es obligatoria.");

        var limpia = new string(cedula.Where(c => !char.IsWhiteSpace(c) && c != '.' && c != '-').ToArray());
        if (limpia.Length is < 7 or > 8 || !limpia.All(char.IsAsciiDigit))
            throw new ReglaNegocioException("La cédula debe tener 7 u 8 dígitos, incluido el verificador.");

        limpia = limpia.PadLeft(8, '0');
        if (!DigitoVerificadorValido(limpia))
            throw new ReglaNegocioException("La cédula no es válida: el dígito verificador no corresponde.");
        return limpia;
    }

    /// <summary>
    /// Dígito verificador de la cédula: los 7 primeros dígitos se multiplican por 2, 9, 8, 7, 6, 3, 4 y se suman;
    /// el verificador es lo que le falta a esa suma para llegar a la siguiente decena (10 − resto, y 0 si el resto es 0).
    /// </summary>
    public static bool DigitoVerificadorValido(string cedula8)
    {
        int[] pesos = [2, 9, 8, 7, 6, 3, 4];
        var suma = 0;
        for (var i = 0; i < 7; i++)
            suma += (cedula8[i] - '0') * pesos[i];
        return (10 - suma % 10) % 10 == cedula8[7] - '0';
    }

    private static string Texto(string valor, string campo)
    {
        if (string.IsNullOrWhiteSpace(valor))
            throw new ReglaNegocioException($"{campo} es obligatorio.");
        var limpio = valor.Trim();
        if (limpio.Length > LargoMaximoNombre)
            throw new ReglaNegocioException($"{campo} admite hasta {LargoMaximoNombre} caracteres.");
        return limpio;
    }
}

/// <summary>
/// Datos del comercio que se imprimen en el comprobante interno (CU-25, RN-19). Hay un solo registro.
/// </summary>
public class DatosComercio
{
    public const int IdUnico = 1;

    public int Id { get; private set; } = IdUnico;
    public string NombreFantasia { get; private set; } = string.Empty;
    public string RazonSocial { get; private set; } = string.Empty;
    public string Rut { get; private set; } = string.Empty;
    public string Direccion { get; private set; } = string.Empty;
    public string Telefono { get; private set; } = string.Empty;
    public string? MensajePie { get; private set; }

    private DatosComercio() { } // Requerido por EF Core

    public DatosComercio(string nombreFantasia, string razonSocial, string rut, string direccion, string telefono, string? mensajePie) =>
        Actualizar(nombreFantasia, razonSocial, rut, direccion, telefono, mensajePie);

    /// <summary>El RUT se valida igual que el de los proveedores (CP-76).</summary>
    public void Actualizar(string nombreFantasia, string razonSocial, string rut, string direccion, string telefono, string? mensajePie)
    {
        NombreFantasia = Obligatorio(nombreFantasia, "El nombre de fantasía", 60);
        RazonSocial = Obligatorio(razonSocial, "La razón social", 150);
        Rut = Proveedor.NormalizarRut(rut);
        Direccion = Obligatorio(direccion, "La dirección", 150);
        Telefono = Obligatorio(telefono, "El teléfono", 30);

        var pie = string.IsNullOrWhiteSpace(mensajePie) ? null : mensajePie.Trim();
        if (pie is not null && pie.Length > 100)
            throw new ReglaNegocioException("El mensaje al pie admite hasta 100 caracteres.");
        MensajePie = pie;
    }

    private static string Obligatorio(string valor, string campo, int largo)
    {
        if (string.IsNullOrWhiteSpace(valor))
            throw new ReglaNegocioException($"{campo} es obligatorio.");
        var limpio = valor.Trim();
        if (limpio.Length > largo)
            throw new ReglaNegocioException($"{campo} admite hasta {largo} caracteres.");
        return limpio;
    }
}
