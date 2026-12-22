using RanchoVa.Domain.Comun;

namespace RanchoVa.Domain.Entidades;

/// <summary>
/// Proveedor que entrega mercadería al comercio (CU-04, RF-03). Los ingresos de mercadería (CU-05)
/// se registran contra un proveedor, por eso no se borra: se desactiva y conserva su historial.
/// Puede ser una empresa, identificada por su RUT, o un productor familiar, identificado por su cédula (RN-20).
/// </summary>
public class Proveedor
{
    public const int LargoMaximoNombre = 100;
    public const int LargoRut = 12;
    public const int LargoMaximoDocumento = 12;
    public const int LargoMaximoTelefono = 30;

    public int Id { get; private set; }
    public string Nombre { get; private set; } = string.Empty;

    public TipoDocumento TipoDocumento { get; private set; } = TipoDocumento.Rut;

    /// <summary>RUT de 12 dígitos o cédula de 8 dígitos, guardado sin puntos ni guiones.</summary>
    public string Documento { get; private set; } = string.Empty;

    /// <summary>Productor familiar: se registra con cédula en lugar de RUT.</summary>
    public bool EsProductor => TipoDocumento == TipoDocumento.Cedula;

    public string? Telefono { get; private set; }
    public bool Activo { get; private set; } = true;

    private Proveedor() { } // Requerido por EF Core

    public Proveedor(string nombre, string documento, string? telefono, TipoDocumento tipo = TipoDocumento.Rut)
    {
        CambiarDocumento(tipo, documento);
        ActualizarDatos(nombre, telefono);
    }

    public void ActualizarDatos(string nombre, string? telefono)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new ReglaNegocioException("El nombre del proveedor es obligatorio.");

        var limpio = nombre.Trim();
        if (limpio.Length > LargoMaximoNombre)
            throw new ReglaNegocioException($"El nombre admite hasta {LargoMaximoNombre} caracteres.");

        var tel = string.IsNullOrWhiteSpace(telefono) ? null : telefono.Trim();
        if (tel is not null && tel.Length > LargoMaximoTelefono)
            throw new ReglaNegocioException($"El teléfono admite hasta {LargoMaximoTelefono} caracteres.");

        Nombre = limpio;
        Telefono = tel;
    }

    /// <summary>Corrige el documento o el tipo (por ejemplo, un productor que sacó RUT). Se vuelve a validar.</summary>
    public void CambiarDocumento(TipoDocumento tipo, string documento)
    {
        Documento = NormalizarDocumento(tipo, documento);
        TipoDocumento = tipo;
    }

    /// <summary>Valida y normaliza el documento según su tipo: RUT (CP-27) o cédula (CP-79).</summary>
    public static string NormalizarDocumento(TipoDocumento tipo, string? documento) => tipo switch
    {
        TipoDocumento.Rut => NormalizarRut(documento),
        TipoDocumento.Cedula => Cliente.NormalizarCedula(documento),
        _ => throw new ReglaNegocioException("El tipo de documento no es válido."),
    };

    public void Desactivar() => Activo = false;

    public void Activar() => Activo = true;

    /// <summary>
    /// Quita puntos, guiones y espacios y valida el RUT (CP-27): 12 dígitos y dígito verificador correcto.
    /// "21-000327-001-7" y "210003270017" son el mismo RUT.
    /// </summary>
    public static string NormalizarRut(string? rut)
    {
        if (string.IsNullOrWhiteSpace(rut))
            throw new ReglaNegocioException("El RUT es obligatorio.");

        var limpio = new string(rut.Where(c => !char.IsWhiteSpace(c) && c != '.' && c != '-').ToArray());
        if (limpio.Length != LargoRut || !limpio.All(char.IsAsciiDigit))
            throw new ReglaNegocioException("El RUT debe tener 12 dígitos.");

        if (!DigitoVerificadorValido(limpio))
            throw new ReglaNegocioException("El RUT no es válido: el dígito verificador no corresponde.");

        return limpio;
    }

    /// <summary>
    /// Dígito verificador del RUT uruguayo (módulo 11): los primeros 11 dígitos se multiplican por
    /// 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2 y se suman. El verificador es 11 menos el resto de dividir
    /// esa suma entre 11; si da 11 vale 0 y si da 10 el RUT no es válido.
    /// </summary>
    public static bool DigitoVerificadorValido(string rut)
    {
        int[] pesos = [4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];
        var suma = 0;
        for (var i = 0; i < pesos.Length; i++)
            suma += (rut[i] - '0') * pesos[i];

        var verificador = 11 - suma % 11;
        if (verificador == 11) verificador = 0;
        if (verificador == 10) return false;

        return verificador == rut[11] - '0';
    }
}
