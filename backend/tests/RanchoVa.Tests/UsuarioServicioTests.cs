using RanchoVa.Application.Comun;
using RanchoVa.Application.Dtos;
using RanchoVa.Application.Persistencia;
using RanchoVa.Application.Seguridad;
using RanchoVa.Application.Servicios;
using RanchoVa.Domain;
using RanchoVa.Domain.Comun;
using RanchoVa.Domain.Entidades;

namespace RanchoVa.Tests;

/// <summary>Pruebas de CU-02 Gestionar usuarios y roles con implementaciones en memoria.</summary>
public class UsuarioServicioTests
{
    private readonly RepositorioUsuariosEnMemoria _usuarios = new();
    private readonly UnidadDeTrabajoFalsa _uow = new();
    private readonly UsuarioServicio _servicio;
    private readonly Usuario _admin;

    public UsuarioServicioTests()
    {
        _servicio = new UsuarioServicio(_usuarios, new HasherFalso(), _uow);
        _admin = Agregar("nico", "Nicolás Repetto", Rol.Administrador);
    }

    private Usuario Agregar(string usuario, string nombre, Rol rol)
    {
        var u = new Usuario(usuario, nombre, rol, "hash:Temporal99");
        _usuarios.Agregar(u);
        return u;
    }

    private static CrearUsuarioDto NuevoCajero(string usuario = "ana") => new(usuario, "Ana Pérez", Rol.Cajero, "Temporal123");

    [Fact] // CP-19
    public async Task Alta_de_cajero_guarda_solo_el_hash_y_pide_cambiar_la_contrasena()
    {
        var creado = await _servicio.CrearAsync(NuevoCajero(), CancellationToken.None);

        Assert.Equal("ana", creado.NombreUsuario);
        Assert.Equal(Rol.Cajero, creado.Rol);
        Assert.True(creado.DebeCambiarContrasena);
        var guardado = _usuarios.Datos.Single(u => u.NombreUsuario == "ana");
        Assert.Equal("hash:Temporal123", guardado.ContrasenaHash); // lo que devuelve el hasher, no la contraseña
        Assert.Equal(1, _uow.VecesGuardado);
    }

    [Fact] // CP-20
    public async Task Alta_con_usuario_repetido_es_rechazada()
    {
        await _servicio.CrearAsync(NuevoCajero("ana"), CancellationToken.None);

        await Assert.ThrowsAsync<ConflictoException>(() => _servicio.CrearAsync(NuevoCajero(" ANA "), CancellationToken.None));
        Assert.Equal(2, _usuarios.Datos.Count); // el Administrador y la primera Ana
    }

    [Fact]
    public async Task Alta_con_contrasena_temporal_debil_es_rechazada()
    {
        var datos = NuevoCajero() with { ContrasenaTemporal = "corta" };

        await Assert.ThrowsAsync<ReglaNegocioException>(() => _servicio.CrearAsync(datos, CancellationToken.None));
        Assert.Single(_usuarios.Datos);
    }

    [Fact] // CP-21
    public async Task Quitar_el_rol_al_unico_Administrador_es_rechazado()
    {
        var otroUsuarioDeSesion = 999; // el cambio lo pide alguien distinto del propio Administrador

        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            _servicio.ActualizarAsync(_admin.Id, new ActualizarUsuarioDto("Nicolás Repetto", Rol.Cajero), otroUsuarioDeSesion, CancellationToken.None));

        Assert.Equal(UsuarioServicio.MensajeUltimoAdministrador, ex.Message);
        Assert.Equal(Rol.Administrador, _admin.Rol);
    }

    [Fact] // CP-10
    public async Task Desactivar_al_unico_Administrador_activo_es_rechazado()
    {
        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            _servicio.CambiarEstadoAsync(_admin.Id, false, 999, CancellationToken.None));

        Assert.True(_admin.Activo);
    }

    [Fact]
    public async Task Con_otro_Administrador_activo_se_puede_desactivar()
    {
        var yanet = Agregar("yanet", "Yanet Pérez", Rol.Administrador);

        var r = await _servicio.CambiarEstadoAsync(_admin.Id, false, yanet.Id, CancellationToken.None);

        Assert.False(r.Activo);
    }

    [Fact]
    public async Task Un_Administrador_no_puede_desactivarse_a_si_mismo()
    {
        Agregar("yanet", "Yanet Pérez", Rol.Administrador);

        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            _servicio.CambiarEstadoAsync(_admin.Id, false, _admin.Id, CancellationToken.None));
    }

    [Fact]
    public async Task Editar_cambia_nombre_y_rol_de_un_cajero()
    {
        var ana = Agregar("ana", "Ana", Rol.Cajero);

        var r = await _servicio.ActualizarAsync(ana.Id, new ActualizarUsuarioDto("Ana Pérez", Rol.Administrador), _admin.Id, CancellationToken.None);

        Assert.Equal("Ana Pérez", r.NombreCompleto);
        Assert.Equal(Rol.Administrador, r.Rol);
    }

    [Fact]
    public async Task Restablecer_contrasena_obliga_a_cambiarla_en_el_proximo_ingreso()
    {
        var ana = Agregar("ana", "Ana Pérez", Rol.Cajero);
        ana.EstablecerContrasena("hash:definitiva1");

        var r = await _servicio.RestablecerContrasenaAsync(ana.Id, new RestablecerContrasenaDto("Nueva12345"), CancellationToken.None);

        Assert.True(r.DebeCambiarContrasena);
        Assert.Equal("hash:Nueva12345", ana.ContrasenaHash);
    }

    [Fact]
    public async Task Modificar_un_usuario_inexistente_devuelve_no_encontrado()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(() =>
            _servicio.CambiarEstadoAsync(12345, false, _admin.Id, CancellationToken.None));
    }

    // ---------- Implementaciones en memoria para las pruebas ----------

    private sealed class RepositorioUsuariosEnMemoria : IUsuarioRepositorio
    {
        private int _proximoId = 1;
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

        // Simula el Id que asigna la base de datos (en la entidad el setter es privado).
        public void Agregar(Usuario usuario)
        {
            typeof(Usuario).GetProperty(nameof(Usuario.Id))!.SetValue(usuario, _proximoId++);
            Datos.Add(usuario);
        }
    }

    private sealed class HasherFalso : IHasherContrasenas
    {
        public string Generar(string contrasena) => "hash:" + contrasena;
        public bool Verificar(string contrasena, string? hashGuardado) => hashGuardado == "hash:" + contrasena;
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
