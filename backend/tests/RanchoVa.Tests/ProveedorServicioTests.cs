using RanchoVa.Application.Comun;
using RanchoVa.Application.Dtos;
using RanchoVa.Application.Persistencia;
using RanchoVa.Application.Servicios;
using RanchoVa.Domain.Comun;
using RanchoVa.Domain.Entidades;

namespace RanchoVa.Tests;

/// <summary>Pruebas de CU-04 Gestionar proveedores y de la validación del RUT.</summary>
public class ProveedorServicioTests
{
    // RUT con dígito verificador correcto: 2·4 + 1·3 + 0·2 + 0·9 + 0·8 + 3·7 + 2·6 + 7·5 + 0·4 + 0·3 + 1·2 = 81;
    // 81 mod 11 = 4; 11 − 4 = 7.
    private const string RutValido = "210003270017";
    private const string OtroRutValido = "211234560019";

    private readonly RepositorioProveedoresEnMemoria _proveedores = new();
    private readonly UnidadDeTrabajoFalsa _uow = new();
    private readonly ProveedorServicio _servicio;

    public ProveedorServicioTests()
    {
        _servicio = new ProveedorServicio(_proveedores, _uow);
    }

    private static GuardarProveedorDto Distribuidora(string rut = RutValido) => new("Distribuidora del Este", rut, "099 123 456");

    [Fact] // CP-26
    public async Task Proveedor_con_RUT_valido_se_crea()
    {
        var creado = await _servicio.CrearAsync(Distribuidora(), CancellationToken.None);

        Assert.Equal("Distribuidora del Este", creado.Nombre);
        Assert.Equal(RutValido, creado.Rut);
        Assert.True(creado.Activo);
        Assert.Equal(1, _uow.VecesGuardado);
    }

    [Fact]
    public async Task El_RUT_se_guarda_sin_puntos_guiones_ni_espacios()
    {
        var creado = await _servicio.CrearAsync(Distribuidora("21-000327-001 7"), CancellationToken.None);

        Assert.Equal(RutValido, creado.Rut);
    }

    [Theory] // CP-27: RUT inválido
    [InlineData("210003270018")]  // dígito verificador incorrecto
    [InlineData("217654320010")]  // el cálculo da 10: no existe un RUT válido con esos 11 dígitos
    [InlineData("21000327001")]   // 11 dígitos
    [InlineData("21000327001A")]  // contiene una letra
    [InlineData("")]
    public async Task RUT_invalido_es_rechazado(string rut)
    {
        await Assert.ThrowsAsync<ReglaNegocioException>(() => _servicio.CrearAsync(Distribuidora(rut), CancellationToken.None));
        Assert.Empty(_proveedores.Datos);
    }

    [Fact] // CP-27: RUT repetido
    public async Task RUT_repetido_es_rechazado()
    {
        await _servicio.CrearAsync(Distribuidora(), CancellationToken.None);

        await Assert.ThrowsAsync<ConflictoException>(() =>
            _servicio.CrearAsync(new GuardarProveedorDto("Otra empresa", "21.000327.001.7", null), CancellationToken.None));
        Assert.Single(_proveedores.Datos);
    }

    [Fact]
    public async Task Editar_al_RUT_de_otro_proveedor_es_rechazado()
    {
        await _servicio.CrearAsync(Distribuidora(RutValido), CancellationToken.None);
        var segundo = await _servicio.CrearAsync(new GuardarProveedorDto("Granja Los Olivos", OtroRutValido, null), CancellationToken.None);

        await Assert.ThrowsAsync<ConflictoException>(() =>
            _servicio.ActualizarAsync(segundo.Id, new GuardarProveedorDto("Granja Los Olivos", RutValido, null), CancellationToken.None));
    }

    [Fact]
    public async Task Desactivar_lo_quita_de_la_lista_de_activos()
    {
        var creado = await _servicio.CrearAsync(Distribuidora(), CancellationToken.None);

        await _servicio.CambiarEstadoAsync(creado.Id, false, CancellationToken.None);

        Assert.Empty(await _servicio.ListarAsync(null, false, CancellationToken.None));
        Assert.Single(await _servicio.ListarAsync(null, true, CancellationToken.None));
    }

    [Fact]
    public void Telefono_vacio_se_guarda_como_nulo()
    {
        var p = new Proveedor("Granja", RutValido, "   ");

        Assert.Null(p.Telefono);
    }

    // ---------- Implementaciones en memoria para las pruebas ----------

    private sealed class RepositorioProveedoresEnMemoria : IProveedorRepositorio
    {
        private int _proximoId = 1;
        public List<Proveedor> Datos { get; } = [];

        public Task<List<Proveedor>> ListarAsync(string? texto, bool incluirInactivos, CancellationToken ct) =>
            Task.FromResult(Datos.Where(p => incluirInactivos || p.Activo).ToList());

        public Task<Proveedor?> ObtenerAsync(int id, CancellationToken ct) =>
            Task.FromResult(Datos.FirstOrDefault(p => p.Id == id));

        public Task<bool> ExisteRutAsync(string rut, int? excluirId, CancellationToken ct) =>
            Task.FromResult(Datos.Any(p => p.Rut == rut && p.Id != excluirId));

        public void Agregar(Proveedor proveedor)
        {
            typeof(Proveedor).GetProperty(nameof(Proveedor.Id))!.SetValue(proveedor, _proximoId++);
            Datos.Add(proveedor);
        }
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
