using RanchoVa.Application.DatosDePrueba;

namespace RanchoVa.Tests;

/// <summary>Verifica que el catálogo de ejemplo respete las reglas del dominio, para que la precarga nunca falle.</summary>
public class DatosDePruebaTests
{
    [Fact]
    public void Todos_los_productos_de_ejemplo_cumplen_las_reglas_del_dominio()
    {
        foreach (var item in CatalogoDePrueba.Productos)
        {
            var producto = item.Crear(); // lanza ReglaNegocioException si algo no cumple (RN-12)
            Assert.Equal(0m, producto.StockActual);
        }
    }

    [Fact]
    public void Los_codigos_no_se_repiten()
    {
        var codigos = CatalogoDePrueba.Productos.Select(p => p.Codigo).ToList();
        Assert.Equal(codigos.Count, codigos.Distinct().Count());
    }

    [Fact]
    public void Hay_productos_en_las_seis_categorias()
    {
        var categorias = CatalogoDePrueba.Productos.Select(p => p.CategoriaId).Distinct().Order();
        Assert.Equal(new[] { 1, 2, 3, 4, 5, 6 }, categorias);
    }
}
