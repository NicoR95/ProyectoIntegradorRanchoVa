using RanchoVa.Application.Archivos;
using RanchoVa.Application.Comun;
using RanchoVa.Application.Dtos;
using RanchoVa.Application.Persistencia;
using RanchoVa.Application.Servicios;
using RanchoVa.Domain;
using RanchoVa.Domain.Comun;
using RanchoVa.Domain.Entidades;

namespace RanchoVa.Tests;

/// <summary>Pruebas de CU-22 Registrar factura de proveedor y CU-23 Registrar pago a proveedor (RN-18).</summary>
public class FacturaProveedorServicioTests
{
    private static readonly byte[] Jpg = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46];
    private static readonly byte[] Pdf = "%PDF-1.7\n"u8.ToArray();
    private static readonly DateTime Ayer = DateTime.Today.AddDays(-1).AddHours(10);

    private readonly RepositorioFacturasEnMemoria _facturas = new();
    private readonly RepositorioProveedoresEnMemoria _proveedores = new();
    private readonly AlmacenEnMemoria _almacen = new();
    private readonly UnidadDeTrabajoFalsa _uow = new();
    private readonly FacturaProveedorServicio _servicio;
    private readonly Proveedor _distribuidora;

    public FacturaProveedorServicioTests()
    {
        _distribuidora = new Proveedor("Distribuidora del Este", "210003270017", null);
        _proveedores.Agregar(_distribuidora);
        _servicio = new FacturaProveedorServicio(_facturas, _proveedores, _almacen, _uow);
    }

    private CrearFacturaDto Factura(string numero = "A-1001", decimal importe = 12500m, DateOnly? vencimiento = null) =>
        new(_distribuidora.Id, numero, Ayer, vencimiento, importe);

    private static ArchivoSubido Archivo(byte[] contenido, string nombre = "factura.jpg") =>
        new(nombre, contenido.Length, new MemoryStream(contenido));

    [Fact] // CP-51
    public async Task Factura_con_foto_queda_pendiente_con_saldo_igual_al_importe()
    {
        var f = await _servicio.CrearAsync(Factura(), Archivo(Jpg), CancellationToken.None);

        Assert.Equal(EstadoFactura.Pendiente, f.Estado);
        Assert.Equal(12500m, f.Saldo);
        Assert.True(f.TieneArchivo);
        Assert.Single(_almacen.Archivos);
        Assert.Equal("image/jpeg", _facturas.Datos[0].ArchivoTipo);
    }

    [Fact]
    public async Task Factura_sin_archivo_se_registra_y_se_adjunta_despues()
    {
        var f = await _servicio.CrearAsync(Factura(), null, CancellationToken.None);
        Assert.False(f.TieneArchivo);

        var conPdf = await _servicio.AdjuntarArchivoAsync(f.Id, Archivo(Pdf, "factura.pdf"), CancellationToken.None);

        Assert.True(conPdf.TieneArchivo);
        Assert.Equal("application/pdf", _facturas.Datos[0].ArchivoTipo);
    }

    [Fact] // CP-52
    public async Task Numero_repetido_para_el_mismo_proveedor_es_rechazado()
    {
        await _servicio.CrearAsync(Factura("A-1001"), null, CancellationToken.None);

        await Assert.ThrowsAsync<ConflictoException>(() => _servicio.CrearAsync(Factura(" a-1001 "), null, CancellationToken.None));
        Assert.Single(_facturas.Datos);
    }

    [Fact] // CP-53: archivo de más de 5 MB
    public async Task Archivo_de_mas_de_5_MB_es_rechazado()
    {
        var grande = new ArchivoSubido("foto.jpg", 8 * 1024 * 1024, new MemoryStream(Jpg));

        await Assert.ThrowsAsync<ReglaNegocioException>(() => _servicio.CrearAsync(Factura(), grande, CancellationToken.None));
        Assert.Empty(_facturas.Datos);
        Assert.Empty(_almacen.Archivos);
    }

    [Fact] // CP-53: formato no permitido, aunque la extensión diga .pdf
    public async Task Archivo_que_no_es_JPG_PNG_ni_PDF_es_rechazado()
    {
        var docx = Archivo("PK\u0003\u0004 contenido de Word"u8.ToArray(), "factura.pdf");

        await Assert.ThrowsAsync<ReglaNegocioException>(() => _servicio.CrearAsync(Factura(), docx, CancellationToken.None));
        Assert.Empty(_almacen.Archivos);
    }

    [Fact] // CP-54
    public async Task Vencimiento_anterior_a_la_fecha_es_rechazado()
    {
        var datos = Factura(vencimiento: DateOnly.FromDateTime(Ayer).AddDays(-1));

        await Assert.ThrowsAsync<ReglaNegocioException>(() => _servicio.CrearAsync(datos, null, CancellationToken.None));
    }

    [Fact]
    public async Task Proveedor_desactivado_no_admite_facturas()
    {
        _distribuidora.Desactivar();

        await Assert.ThrowsAsync<ReglaNegocioException>(() => _servicio.CrearAsync(Factura(), null, CancellationToken.None));
    }

    [Fact] // CP-55 y CP-56
    public async Task Pagos_parciales_hasta_saldar_la_factura()
    {
        var f = await _servicio.CrearAsync(Factura(importe: 12500m), null, CancellationToken.None);

        var parcial = await _servicio.RegistrarPagoAsync(f.Id, new RegistrarPagoDto(DateTime.Now, 5000m, MedioPagoProveedor.Transferencia, "TRF 4455"), CancellationToken.None);
        Assert.Equal(EstadoFactura.PagoParcial, parcial.Estado);
        Assert.Equal(7500m, parcial.Saldo);

        var pagada = await _servicio.RegistrarPagoAsync(f.Id, new RegistrarPagoDto(DateTime.Now, 7500m, MedioPagoProveedor.Efectivo, null), CancellationToken.None);
        Assert.Equal(EstadoFactura.Pagada, pagada.Estado);
        Assert.Equal(0m, pagada.Saldo);
        Assert.Equal(2, pagada.Pagos.Count);
    }

    [Fact] // CP-57
    public async Task Pago_mayor_al_saldo_es_rechazado()
    {
        var f = await _servicio.CrearAsync(Factura(importe: 12500m), null, CancellationToken.None);
        await _servicio.RegistrarPagoAsync(f.Id, new RegistrarPagoDto(DateTime.Now, 5000m, MedioPagoProveedor.Transferencia, null), CancellationToken.None);

        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            _servicio.RegistrarPagoAsync(f.Id, new RegistrarPagoDto(DateTime.Now, 8000m, MedioPagoProveedor.Efectivo, null), CancellationToken.None));
        Assert.Equal(7500m, _facturas.Datos[0].Saldo);
    }

    [Fact]
    public void Factura_pagada_no_admite_mas_pagos()
    {
        var f = new FacturaProveedor(1, "B-1", Ayer, null, 1000m);
        f.RegistrarPago(DateTime.Now, 1000m, MedioPagoProveedor.Efectivo, null);

        Assert.Throws<ReglaNegocioException>(() => f.RegistrarPago(DateTime.Now, 1m, MedioPagoProveedor.Efectivo, null));
    }

    [Fact] // CP-58
    public void Factura_con_saldo_y_vencimiento_pasado_esta_vencida()
    {
        var fecha = new DateTime(2026, 11, 1, 9, 0, 0);
        var f = new FacturaProveedor(1, "C-1", fecha, new DateOnly(2026, 12, 1), 1000m);

        Assert.False(f.EstaVencida(new DateOnly(2026, 12, 1))); // vence ese día: todavía no está vencida
        Assert.True(f.EstaVencida(new DateOnly(2026, 12, 2)));

        f.RegistrarPago(fecha, 1000m, MedioPagoProveedor.Transferencia, null);
        Assert.False(f.EstaVencida(new DateOnly(2026, 12, 2))); // pagada: ya no cuenta como vencida
    }

    [Fact]
    public void Importe_con_mas_de_dos_decimales_es_rechazado()
    {
        Assert.Throws<ReglaNegocioException>(() => new FacturaProveedor(1, "D-1", Ayer, null, 100.555m));
    }

    // ---------- Implementaciones en memoria para las pruebas ----------

    private static void AsignarId<T>(T entidad, int id) => typeof(T).GetProperty("Id")!.SetValue(entidad, id);

    private sealed class RepositorioFacturasEnMemoria : IFacturaProveedorRepositorio
    {
        public List<FacturaProveedor> Datos { get; } = [];

        public Task<List<FacturaProveedor>> ListarAsync(int? proveedorId, DateOnly? desde, DateOnly? hasta, CancellationToken ct) =>
            Task.FromResult(Datos.Where(f => proveedorId is null || f.ProveedorId == proveedorId).ToList());

        public Task<FacturaProveedor?> ObtenerAsync(int id, CancellationToken ct) => Task.FromResult(Datos.FirstOrDefault(f => f.Id == id));

        public Task<bool> ExisteNumeroAsync(int proveedorId, string numero, CancellationToken ct) =>
            Task.FromResult(Datos.Any(f => f.ProveedorId == proveedorId && f.Numero == numero));

        public void Agregar(FacturaProveedor factura)
        {
            AsignarId(factura, Datos.Count + 1);
            Datos.Add(factura);
        }
    }

    private sealed class RepositorioProveedoresEnMemoria : IProveedorRepositorio
    {
        private readonly List<Proveedor> _datos = [];

        public Task<List<Proveedor>> ListarAsync(string? texto, bool incluirInactivos, CancellationToken ct) => Task.FromResult(_datos.ToList());
        public Task<Proveedor?> ObtenerAsync(int id, CancellationToken ct) => Task.FromResult(_datos.FirstOrDefault(p => p.Id == id));
        public Task<bool> ExisteDocumentoAsync(string documento, int? excluirId, CancellationToken ct) => Task.FromResult(_datos.Any(p => p.Documento == documento));

        public void Agregar(Proveedor proveedor)
        {
            AsignarId(proveedor, _datos.Count + 1);
            _datos.Add(proveedor);
        }
    }

    private sealed class AlmacenEnMemoria : IAlmacenArchivos
    {
        public Dictionary<string, byte[]> Archivos { get; } = new();

        public async Task<string> GuardarAsync(Stream contenido, string extension, CancellationToken ct)
        {
            using var memoria = new MemoryStream();
            await contenido.CopyToAsync(memoria, ct);
            var clave = $"prueba/{Archivos.Count + 1}{extension}";
            Archivos[clave] = memoria.ToArray();
            return clave;
        }

        public Stream? Abrir(string clave) => Archivos.TryGetValue(clave, out var b) ? new MemoryStream(b) : null;

        public void Eliminar(string clave) => Archivos.Remove(clave);
    }

    private sealed class UnidadDeTrabajoFalsa : IUnidadDeTrabajo
    {
        public Task GuardarAsync(CancellationToken ct) => Task.CompletedTask;
    }
}
