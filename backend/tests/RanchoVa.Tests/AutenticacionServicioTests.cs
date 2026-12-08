using RanchoVa.Application.Comun;
using RanchoVa.Application.Dtos;
using RanchoVa.Application.Persistencia;
using RanchoVa.Application.Seguridad;
using RanchoVa.Application.Servicios;
using RanchoVa.Domain;
using RanchoVa.Domain.Comun;
using RanchoVa.Domain.Entidades;

namespace RanchoVa.Tests;

/// <summary>Pruebas del inicio de sesión (CU-01) con implementaciones en memoria.</summary>
public class AutenticacionServicioTests
{
    private readonly RepositorioUsuariosEnMemoria _usuarios = new();
    private readonly HasherFalso _hasher = new();
    private readonly UnidadDeTrabajoFalsa _uow = new();
    private readonly AutenticacionServicio _servicio;

    public AutenticacionServicioTests()
    {
        _servicio = new AutenticacionServicio(_usuarios, _hasher, new GeneradorTokenFalso(), _uow);
    }

    /// <summary>Usuario que ya eligió su contraseña definitiva.</summary>
    private Usuario Cajero(string contrasena = "mostrador1")
    {
        var u = new Usuario("ana", "Ana Pérez", Rol.Cajero, _hasher.Generar("Temporal99"));
        u.EstablecerContrasena(_hasher.Generar(contrasena));
        _usuarios.Datos.Add(u);
        return u;
    }

    private static IniciarSesionDto Login(string usuario, string contrasena) => new(usuario, contrasena);

    [Fact] // CP-15
    public async Task Credenciales_correctas_entregan_token_y_perfil()
    {
        Cajero();

        var r = await _servicio.IniciarSesionAsync(Login("ana", "mostrador1"), CancellationToken.None);

        Assert.False(r.DebeCambiarContrasena);
        Assert.Equal("token-ana", r.Token);
        Assert.Equal(Rol.Cajero, r.Perfil!.Rol);
        Assert.NotNull(_usuarios.Datos[0].UltimoIngreso);
        Assert.Equal(1, _uow.VecesGuardado);
    }

    [Fact]
    public async Task El_nombre_de_usuario_no_distingue_mayusculas_ni_espacios()
    {
        Cajero();

        var r = await _servicio.IniciarSesionAsync(Login("  ANA ", "mostrador1"), CancellationToken.None);

        Assert.NotNull(r.Token);
    }

    [Fact] // CP-16
    public async Task Contrasena_incorrecta_se_rechaza_con_mensaje_generico()
    {
        Cajero();

        var error = await Assert.ThrowsAsync<CredencialesInvalidasException>(
            () => _servicio.IniciarSesionAsync(Login("ana", "otra1234"), CancellationToken.None));

        Assert.Equal(AutenticacionServicio.MensajeCredencialesInvalidas, error.Message);
        Assert.Equal(0, _uow.VecesGuardado);
    }

    [Fact] // CP-16: mismo mensaje que con contraseña incorrecta
    public async Task Usuario_inexistente_recibe_el_mismo_mensaje()
    {
        var error = await Assert.ThrowsAsync<CredencialesInvalidasException>(
            () => _servicio.IniciarSesionAsync(Login("noexiste", "algo1234"), CancellationToken.None));

        Assert.Equal(AutenticacionServicio.MensajeCredencialesInvalidas, error.Message);
        Assert.Equal(1, _hasher.VerificacionesConHashNulo); // igual se calculó el hash
    }

    [Fact] // CP-17
    public async Task Usuario_desactivado_no_puede_ingresar()
    {
        Cajero().Desactivar();

        await Assert.ThrowsAsync<AccesoDenegadoException>(
            () => _servicio.IniciarSesionAsync(Login("ana", "mostrador1"), CancellationToken.None));
    }

    [Fact]
    public async Task Campos_vacios_se_rechazan()
    {
        await Assert.ThrowsAsync<ReglaNegocioException>(
            () => _servicio.IniciarSesionAsync(Login(" ", ""), CancellationToken.None));
    }

    [Fact] // CP-39
    public async Task Primer_ingreso_pide_contrasena_nueva_y_no_entrega_token()
    {
        _usuarios.Datos.Add(new Usuario("ana", "Ana Pérez", Rol.Cajero, _hasher.Generar("Temporal99")));

        var r = await _servicio.IniciarSesionAsync(Login("ana", "Temporal99"), CancellationToken.None);

        Assert.True(r.DebeCambiarContrasena);
        Assert.Null(r.Token);
    }

    [Fact] // CP-39
    public async Task Elegir_contrasena_nueva_entrega_token_y_reemplaza_la_temporal()
    {
        _usuarios.Datos.Add(new Usuario("ana", "Ana Pérez", Rol.Cajero, _hasher.Generar("Temporal99")));

        var r = await _servicio.EstablecerContrasenaAsync(new NuevaContrasenaDto("ana", "Temporal99", "mostrador1"), CancellationToken.None);

        Assert.NotNull(r.Token);
        Assert.False(_usuarios.Datos[0].DebeCambiarContrasena);
        await Assert.ThrowsAsync<CredencialesInvalidasException>(
            () => _servicio.IniciarSesionAsync(Login("ana", "Temporal99"), CancellationToken.None));
    }

    [Theory]
    [InlineData("corta1")]      // menos de 8 caracteres
    [InlineData("sinnumeros")]  // sin números
    [InlineData("Temporal99")]  // igual a la temporal
    public async Task Contrasena_nueva_invalida_se_rechaza(string nueva)
    {
        _usuarios.Datos.Add(new Usuario("ana", "Ana Pérez", Rol.Cajero, _hasher.Generar("Temporal99")));

        await Assert.ThrowsAsync<ReglaNegocioException>(
            () => _servicio.EstablecerContrasenaAsync(new NuevaContrasenaDto("ana", "Temporal99", nueva), CancellationToken.None));
        Assert.True(_usuarios.Datos[0].DebeCambiarContrasena);
    }

    [Fact]
    public async Task Administrador_inicial_se_crea_solo_si_la_base_esta_vacia()
    {
        var servicio = new AdministradorInicialServicio(_usuarios, _hasher, _uow);

        var temporal = await servicio.CrearSiNoHayUsuariosAsync("nrepetto", "Nicolás Repetto", CancellationToken.None);
        var segunda = await servicio.CrearSiNoHayUsuariosAsync("otro", "Otro", CancellationToken.None);

        Assert.NotNull(temporal);
        Assert.True(PoliticaContrasena.Cumple(temporal));
        Assert.Null(segunda);
        var admin = Assert.Single(_usuarios.Datos);
        Assert.Equal(Rol.Administrador, admin.Rol);
        Assert.True(admin.DebeCambiarContrasena);
    }

    // ---------- Implementaciones en memoria para las pruebas ----------

    private sealed class RepositorioUsuariosEnMemoria : IUsuarioRepositorio
    {
        public List<Usuario> Datos { get; } = [];

        public Task<Usuario?> ObtenerPorNombreUsuarioAsync(string nombreUsuario, CancellationToken ct) =>
            Task.FromResult(Datos.FirstOrDefault(u => u.NombreUsuario == nombreUsuario));

        public Task<Usuario?> ObtenerAsync(int id, CancellationToken ct) =>
            Task.FromResult(Datos.FirstOrDefault(u => u.Id == id));

        public Task<bool> EstaActivoAsync(int id, CancellationToken ct) =>
            Task.FromResult(Datos.Any(u => u.Id == id && u.Activo));

        public Task<bool> HayUsuariosAsync(CancellationToken ct) => Task.FromResult(Datos.Count > 0);

        public Task<List<Usuario>> ListarAsync(CancellationToken ct) => Task.FromResult(Datos.ToList());

        public Task<Usuario?> ObtenerParaModificarAsync(int id, CancellationToken ct) =>
            Task.FromResult(Datos.FirstOrDefault(u => u.Id == id));

        public Task<int> ContarAdministradoresActivosAsync(CancellationToken ct) =>
            Task.FromResult(Datos.Count(u => u.Rol == Rol.Administrador && u.Activo));

        public void Agregar(Usuario usuario) => Datos.Add(usuario);
    }

    /// <summary>Hash trivial para probar la lógica del servicio sin el costo de PBKDF2.</summary>
    private sealed class HasherFalso : IHasherContrasenas
    {
        public int VerificacionesConHashNulo { get; private set; }

        public string Generar(string contrasena) => "hash:" + contrasena;

        public bool Verificar(string contrasena, string? hashGuardado)
        {
            if (hashGuardado is null)
                VerificacionesConHashNulo++;
            return hashGuardado == "hash:" + contrasena;
        }
    }

    private sealed class GeneradorTokenFalso : IGeneradorToken
    {
        public TokenEmitido Generar(Usuario usuario) => new("token-" + usuario.NombreUsuario, DateTime.UtcNow.AddHours(8));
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
