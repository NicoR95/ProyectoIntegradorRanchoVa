using RanchoVa.Application.Seguridad;
using RanchoVa.Domain.Comun;
using RanchoVa.Infrastructure.Seguridad;

namespace RanchoVa.Tests;

/// <summary>Pruebas del hash de contraseñas (PBKDF2) y de la política de contraseñas (RNF-01).</summary>
public class SeguridadTests
{
    private readonly HasherContrasenasPbkdf2 _hasher = new();

    [Fact]
    public void El_hash_verifica_la_contrasena_correcta_y_rechaza_otra()
    {
        var hash = _hasher.Generar("mostrador1");

        Assert.True(_hasher.Verificar("mostrador1", hash));
        Assert.False(_hasher.Verificar("Mostrador1", hash));
        Assert.DoesNotContain("mostrador1", hash); // nunca se guarda la contraseña
    }

    [Fact]
    public void La_misma_contrasena_genera_hashes_distintos_por_la_sal()
    {
        Assert.NotEqual(_hasher.Generar("mostrador1"), _hasher.Generar("mostrador1"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("texto-cualquiera")]
    [InlineData("PBKDF2-SHA256$abc$xx$yy")]
    public void Un_hash_inexistente_o_invalido_no_verifica(string? hash)
    {
        Assert.False(_hasher.Verificar("mostrador1", hash));
    }

    [Theory]
    [InlineData("mostrador1", true)]
    [InlineData("12345678", true)]
    [InlineData("corta1", false)]      // menos de 8 caracteres
    [InlineData("sinnumeros", false)]  // sin números
    [InlineData("", false)]
    public void Politica_de_contrasenas(string contrasena, bool cumple)
    {
        Assert.Equal(cumple, PoliticaContrasena.Cumple(contrasena));
    }

    [Fact]
    public void Las_contrasenas_temporales_cumplen_la_politica()
    {
        for (var i = 0; i < 200; i++)
            Assert.True(PoliticaContrasena.Cumple(GeneradorContrasenaTemporal.Generar()));
    }
}
