using RanchoVa.Application.Comun;
using RanchoVa.Application.Dtos;
using RanchoVa.Application.Persistencia;
using RanchoVa.Domain;
using RanchoVa.Domain.Entidades;

namespace RanchoVa.Application.Servicios;

/// <summary>
/// RF-16 Canal interno: el Administrador publica notas, tareas y novedades para el mostrador; el sistema
/// agrega los cambios de precio; el Cajero los ve en su inicio y marca las tareas como hechas.
/// </summary>
public sealed class AvisoServicio(IAvisoRepositorio avisos, IUsuarioRepositorio usuarios, IUnidadDeTrabajo unidadDeTrabajo)
{
    /// <summary>Lo que no está fijado ni es una tarea pendiente se muestra durante 30 días.</summary>
    public const int DiasVisibles = 30;

    public async Task<List<AvisoDto>> ListarAsync(CancellationToken ct)
    {
        var lista = await avisos.ListarVigentesAsync(DateTime.Now.AddDays(-DiasVisibles), ct);
        var nombres = await NombresAsync(ct);
        return lista.Select(a => ADto(a, nombres)).ToList();
    }

    public async Task<AvisoDto> CrearAsync(CrearAvisoDto datos, int autorId, CancellationToken ct)
    {
        var aviso = new Aviso(datos.Tipo, datos.Titulo, datos.Texto, datos.Fijado, datos.VenceEl, autorId, DateTime.Now);
        avisos.Agregar(aviso);
        await unidadDeTrabajo.GuardarAsync(ct);
        return ADto(aviso, await NombresAsync(ct));
    }

    public Task<AvisoDto> CompletarAsync(int id, int usuarioId, CancellationToken ct) =>
        CambiarAsync(id, a => a.Completar(usuarioId, DateTime.Now), ct);

    public Task<AvisoDto> ReabrirAsync(int id, CancellationToken ct) => CambiarAsync(id, a => a.Reabrir(), ct);

    public Task<AvisoDto> FijarAsync(int id, bool fijado, CancellationToken ct) => CambiarAsync(id, a => a.CambiarFijado(fijado), ct);

    public Task<AvisoDto> ArchivarAsync(int id, CancellationToken ct) => CambiarAsync(id, a => a.Archivar(), ct);

    private async Task<AvisoDto> CambiarAsync(int id, Action<Aviso> cambio, CancellationToken ct)
    {
        var aviso = await avisos.ObtenerAsync(id, ct) ?? throw new NoEncontradoException($"No existe el aviso {id}.");
        cambio(aviso);
        await unidadDeTrabajo.GuardarAsync(ct);
        return ADto(aviso, await NombresAsync(ct));
    }

    private async Task<Dictionary<int, string>> NombresAsync(CancellationToken ct) =>
        (await usuarios.ListarAsync(ct)).ToDictionary(u => u.Id, u => u.NombreCompleto);

    private static AvisoDto ADto(Aviso a, Dictionary<int, string> nombres) => new(
        a.Id,
        a.Tipo,
        a.Titulo,
        a.Texto,
        a.Fijado,
        a.Fecha,
        a.AutorId is { } autor ? nombres.GetValueOrDefault(autor, "—") : "Sistema",
        a.VenceEl,
        a.Completado,
        a.CompletadoPorId is { } quien ? nombres.GetValueOrDefault(quien, "—") : null,
        a.CompletadoEn);
}
