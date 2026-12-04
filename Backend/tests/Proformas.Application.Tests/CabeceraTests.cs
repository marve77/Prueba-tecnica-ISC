using Proformas.Application;
using Xunit;

namespace Proformas.Application.Tests;

public class CabeceraTests
{
    private static readonly Sesion Sesion = new("EMP", "ANA", 2026, 12, "96b61aa2-401f-4c9e-9ddf-cbb080ee73ee");

    [Fact]
    public async Task Documento_en_uso_por_otra_sesion_es_solo_lectura()
    {
        var db = new Transaccion { Doc = new Cabecera { Tipo = "COT", Numero = "         1", Estatus = "O", UsuarioEnUso = "OTRO" } };
        var result = await new CabeceraService(new Repo(db)).AbrirAsync(Sesion, "COT", "1", default);
        Assert.Equal("navegar", result.Modo);
        Assert.NotNull(result.Motivo);
        Assert.False(db.Tomado);
    }

    [Fact]
    public async Task Documento_libre_se_toma_para_editar()
    {
        var db = new Transaccion { Doc = new Cabecera { Tipo = "COT", Numero = "         1", Estatus = "O", UsuarioEnUso = "" } };
        var result = await new CabeceraService(new Repo(db)).AbrirAsync(Sesion, "COT", "1", default);
        Assert.Equal("modificar", result.Modo);
        Assert.True(db.Tomado);
    }

    [Fact]
    public async Task Abrir_usa_fecha_documento_si_no_hay_vencimiento()
    {
        var fecha = new DateTime(2026, 12, 4);
        var db = new Transaccion { Doc = new Cabecera { Numero = "         1", Estatus = "O", Fecha = fecha } };
        var resultado = await new CabeceraService(new Repo(db)).AbrirAsync(Sesion, "COT", "1", default);
        Assert.Equal(fecha, resultado.Cabecera.Vencimiento);
    }

    [Fact]
    public async Task Abrir_conserva_vencimiento_existente()
    {
        var vencimiento = new DateTime(2027, 1, 3);
        var db = new Transaccion { Doc = new Cabecera { Numero = "         1", Estatus = "O", Fecha = new DateTime(2026, 12, 4), Vencimiento = vencimiento } };
        var resultado = await new CabeceraService(new Repo(db)).AbrirAsync(Sesion, "COT", "1", default);
        Assert.Equal(vencimiento, resultado.Cabecera.Vencimiento);
    }

    [Fact]
    public async Task Actualizar_sin_propiedad_devuelve_conflicto()
    {
        var db = new Transaccion { Doc = new Cabecera { Tipo = "COT", Numero = "         1", Estatus = "O", UsuarioEnUso = "OTRO" } };
        var solicitud = new CabeceraSolicitud("CLIE", 1, "BOD01", new DateTime(2026, 12, 4), "CON", 1, "CF", "Cliente", "", "");
        await Assert.ThrowsAsync<DocumentoSoloLecturaException>(() => new CabeceraService(new Repo(db)).ActualizarAsync(Sesion, "COT", "1", solicitud, default));
        Assert.False(db.Guardado);
    }

    private sealed class Repo(Transaccion db) : ICabeceraRepository
    {
        public Task<ICabeceraTransaccion> IniciarAsync(CancellationToken ct) => Task.FromResult<ICabeceraTransaccion>(db);
    }
    private sealed class Transaccion : ICabeceraTransaccion
    {
        public Cabecera? Doc { get; init; }
        public bool Tomado { get; private set; }
        public bool Guardado { get; private set; }
        public Task<Cabecera?> BuscarAsync(Sesion s, string t, string n, CancellationToken ct) => Task.FromResult(Doc);
        public Task<bool> CierreAsync(Sesion s, CancellationToken ct) => Task.FromResult(false);
        public Task<IReadOnlyList<LineaConsulta>> LineasAsync(Sesion s, string t, string n, CancellationToken ct) => Task.FromResult<IReadOnlyList<LineaConsulta>>([]);
        public Task<ClienteDatos?> ClienteAsync(Sesion s, string c, CancellationToken ct) => throw new NotImplementedException();
        public Task<bool> VendedorAsync(Sesion s, int v, CancellationToken ct) => throw new NotImplementedException();
        public Task<bool> BodegaAsync(Sesion s, string b, CancellationToken ct) => throw new NotImplementedException();
        public Task<int> TomarAsync(Sesion s, string t, string n, string i, CancellationToken ct) { Tomado = true; return Task.FromResult(1); }
        public Task<int> ActualizarAsync(Sesion s, string t, string n, string i, CabeceraSolicitud d, ClienteDatos c, int dias, CancellationToken ct) { Guardado = true; return Task.FromResult(1); }
        public Task ConfirmarAsync(CancellationToken ct) => Task.CompletedTask;
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
