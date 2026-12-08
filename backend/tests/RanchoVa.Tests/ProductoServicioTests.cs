using RanchoVa.Application.Comun;
using RanchoVa.Application.Dtos;
using RanchoVa.Application.Persistencia;
using RanchoVa.Application.Servicios;
using RanchoVa.Domain;
using RanchoVa.Domain.Comun;
using RanchoVa.Domain.Entidades;

namespace RanchoVa.Tests;

/// <summary>Pruebas del servicio de productos (CU-03) con repositorios en memoria.</summary>
public class ProductoServicioTests
{
    private readonly RepositorioProductosEnMemoria _productos = new();
    private readonly RepositorioCategoriasEnMemoria _categorias = new();
    private readonly UnidadDeTrabajoFalsa _uow = new();
    private readonly ProductoServicio _servicio;

    public ProductoServicioTests()
    {
        _categorias.Datos[2] = new Categoria("Verduras");
        var inactiva = new Categoria("Temporada");
        inactiva.Desactivar();
        _categorias.Datos[9] = inactiva;

        _servicio = new ProductoServicio(_productos, _categorias, _uow);
    }

    private static CrearProductoDto Tomate(string codigo = "VER-001") =>
        new(codigo, "Tomate perita", 2, UnidadMedida.Kg, 80m, 5m);

    [Fact] // CP-23
    public async Task Crear_producto_valido_lo_guarda()
    {
        var creado = await _servicio.CrearAsync(Tomate(), CancellationToken.None);

        Assert.Equal("VER-001", creado.Codigo);
        Assert.Equal("Verduras", creado.Categoria);
        Assert.Equal(0m, creado.StockActual);
        Assert.Single(_productos.Datos);
        Assert.Equal(1, _uow.VecesGuardado);
    }

    [Fact] // CP-24
    public async Task Crear_con_codigo_repetido_es_rechazado()
    {
        await _servicio.CrearAsync(Tomate("VER-001"), CancellationToken.None);

        await Assert.ThrowsAsync<ConflictoException>(() => _servicio.CrearAsync(Tomate("ver-001"), CancellationToken.None));
        Assert.Single(_productos.Datos);
    }

    [Fact]
    public async Task Crear_en_categoria_desactivada_es_rechazado()
    {
        var datos = Tomate() with { CategoriaId = 9 };

        await Assert.ThrowsAsync<ReglaNegocioException>(() => _servicio.CrearAsync(datos, CancellationToken.None));
        Assert.Empty(_productos.Datos);
    }

    [Fact] // CP-49
    public async Task Buscar_por_codigo_de_barras_devuelve_el_producto_activo()
    {
        await _servicio.CrearAsync(Tomate("7730205031234"), CancellationToken.None);

        var encontrado = await _servicio.ObtenerPorCodigoAsync(" 7730205031234 ", CancellationToken.None);

        Assert.Equal("Tomate perita", encontrado.Nombre);
        Assert.Equal(80m, encontrado.PrecioVenta);
    }

    [Fact] // CP-50
    public async Task Buscar_por_codigo_inexistente_avisa_que_no_se_encontro()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.ObtenerPorCodigoAsync("0000000000000", CancellationToken.None));
    }

    [Fact] // CP-50
    public async Task Buscar_por_codigo_de_un_producto_inactivo_no_lo_devuelve()
    {
        await _servicio.CrearAsync(Tomate("7730205031234"), CancellationToken.None);
        _productos.Datos[0].Desactivar();

        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.ObtenerPorCodigoAsync("7730205031234", CancellationToken.None));
    }

    // ---------- Implementaciones en memoria para las pruebas ----------

    private sealed class RepositorioProductosEnMemoria : IProductoRepositorio
    {
        public List<Producto> Datos { get; } = [];

        public Task<List<Producto>> BuscarAsync(string? texto, int? categoriaId, bool incluirInactivos, CancellationToken ct) =>
            Task.FromResult(Datos.Where(p => incluirInactivos || p.Activo).ToList());

        public Task<Producto?> ObtenerAsync(int id, CancellationToken ct) =>
            Task.FromResult(Datos.FirstOrDefault(p => p.Id == id));

        public Task<bool> ExisteCodigoAsync(string codigo, int? excluirId, CancellationToken ct) =>
            Task.FromResult(Datos.Any(p => p.Codigo == codigo && p.Id != excluirId));

        public Task<Producto?> ObtenerPorCodigoAsync(string codigo, CancellationToken ct) =>
            Task.FromResult(Datos.FirstOrDefault(p => p.Codigo == codigo));

        public void Agregar(Producto producto) => Datos.Add(producto);
    }

    private sealed class RepositorioCategoriasEnMemoria : ICategoriaRepositorio
    {
        public Dictionary<int, Categoria> Datos { get; } = new();

        public Task<List<Categoria>> ListarAsync(bool incluirInactivas, CancellationToken ct) =>
            Task.FromResult(Datos.Values.Where(c => incluirInactivas || c.Activa).ToList());

        public Task<Categoria?> ObtenerAsync(int id, CancellationToken ct) =>
            Task.FromResult(Datos.GetValueOrDefault(id));

        public Task<bool> ExisteNombreAsync(string nombre, int? excluirId, CancellationToken ct) =>
            Task.FromResult(Datos.Values.Any(c => c.Nombre == nombre));

        public void Agregar(Categoria categoria) => Datos[Datos.Count + 100] = categoria;
    }

    private sealed class UnidadDeTrabajoFalsa : IUnidadDeTrabajo
    {
        public int VecesGuardado { get; private set; }

        public Task GuardarAsync(CancellationToken ct)
        {
            VecesGuardado++;
            return Task.CompletedTask;
        }
    }
}
