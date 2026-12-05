using Proformas.Application;
using Xunit;

namespace Proformas.Application.Tests;

public class CreacionTests
{
    private static readonly Sesion Sesion = new("EMP-PRUEBA", "EVALUADOR", 2026, 12);

    [Fact]
    public async Task Crear_inserta_antes_de_intentar_incrementar_el_correlativo()
    {
        var repo = new RepositorioFalso();
        var servicio = Servicio(repo);
        var resultado = await servicio.CrearAsync(Sesion, new(" COT ", " 1 "), default);
        Assert.Equal(new ProformaCreada("COT", "1"), resultado);
        Assert.Equal("         1", repo.Transaccion.Documento!.Numero);
        Assert.Equal("CON", repo.Transaccion.Documento.Condicion);
        Assert.Equal(new[] { "tipo", "existe", "cierre", "cambio", "insertar", "incrementar", "dispose" }, repo.Transaccion.Pasos);
    }

    [Fact]
    public async Task Periodo_cerrado_no_inserta_ni_confirma()
    {
        var repo = new RepositorioFalso();
        repo.Transaccion.Cerrado = true;
        var error = await Assert.ThrowsAsync<ReglaNegocioException>(() => Servicio(repo).CrearAsync(Sesion, new("COT", "1"), default));
        Assert.Contains("cerrado", error.Message);
        Assert.DoesNotContain("insertar", repo.Transaccion.Pasos);
        Assert.DoesNotContain("confirmar", repo.Transaccion.Pasos);
        Assert.Contains("dispose", repo.Transaccion.Pasos);
    }

    [Fact]
    public async Task Correlativo_superior_se_rechaza_sin_insertar()
    {
        var repo = new RepositorioFalso();
        await Assert.ThrowsAsync<ReglaNegocioException>(() => Servicio(repo).CrearAsync(Sesion, new("COT", "2"), default));
        Assert.DoesNotContain("insertar", repo.Transaccion.Pasos);
    }

    [Fact]
    public async Task Error_en_incremento_no_revierte_el_documento()
    {
        var repo = new RepositorioFalso();
        repo.Transaccion.IncrementoExitoso = false;
        var resultado = await Servicio(repo).CrearAsync(Sesion, new("COT", "1"), default);
        Assert.Equal("1", resultado.Numero);
        Assert.Contains("insertar", repo.Transaccion.Pasos);
        Assert.Contains("incrementar", repo.Transaccion.Pasos);
        Assert.Contains("dispose", repo.Transaccion.Pasos);
    }

    [Fact]
    public async Task Numero_menor_permitido_no_obliga_a_incrementar()
    {
        var repo = new RepositorioFalso();
        repo.Transaccion.Tipo = new("COT", "SAL", "N", 2, false, "BOD01", "CON");
        repo.Transaccion.IncrementoExitoso = true;
        await Servicio(repo).CrearAsync(Sesion, new("COT", "1"), default);
        Assert.Contains("incrementar", repo.Transaccion.Pasos);
    }

    private static DocumentosService Servicio(RepositorioFalso repo) => new(repo, new ParametrosOptions { VPAR_concre = "CON" });

    [Fact]
    public async Task Crear_usa_fecha_cliente_y_cambio_uno_si_no_recupera_parametros()
    {
        var repo = new RepositorioFalso();
        repo.Transaccion.Cambio = null;
        var fecha = new DateTime(2026, 12, 4, 10, 11, 12);
        await Servicio(repo).CrearAsync(Sesion, new("COT", "1", fecha), default);
        Assert.Equal(1, repo.Transaccion.Documento!.Cambio);
        Assert.Equal(fecha.Date, repo.Transaccion.Documento.Fecha);
        Assert.Equal("10:11:12", repo.Transaccion.Documento.Hora);
    }

    private sealed class RepositorioFalso : IDocumentosRepository
    {
        public TransaccionFalsa Transaccion { get; } = new();
        public Task<ICreacionDocumento> IniciarCreacionAsync(CancellationToken ct) => Task.FromResult<ICreacionDocumento>(Transaccion);
        public Task<IReadOnlyList<TipoDocumento>> ListarTiposAsync(Sesion s, CancellationToken ct) => throw new NotImplementedException();
        public Task<IReadOnlyList<ResumenProforma>> ListarAsync(Sesion s, CancellationToken ct) => throw new NotImplementedException();
        public Task<int> LiberarAsync(Sesion s, string t, string n, string i, CancellationToken ct) => throw new NotImplementedException();
    }

    private sealed class TransaccionFalsa : ICreacionDocumento
    {
        public List<string> Pasos { get; } = [];
        public TipoCreacion? Tipo { get; set; } = new("COT", "SAL", "N", 1, true, "BOD01", "CON");
        public bool Cerrado { get; set; }
        public double? Cambio { get; set; } = 7.8;
        public bool IncrementoExitoso { get; set; } = true;
        public DatosNuevaProforma? Documento { get; private set; }
        public Task<TipoCreacion?> ObtenerTipoAsync(string e, string t, CancellationToken ct) { Pasos.Add("tipo"); return Task.FromResult(Tipo); }
        public Task<bool> ExisteDocumentoAsync(string e, string t, string n, CancellationToken ct) { Pasos.Add("existe"); return Task.FromResult(false); }
        public Task<bool> ExisteCierreAsync(Sesion s, CancellationToken ct) { Pasos.Add("cierre"); return Task.FromResult(Cerrado); }
        public Task<double?> ObtenerTipoCambioAsync(string e, CancellationToken ct) { Pasos.Add("cambio"); return Task.FromResult(Cambio); }
        public Task InsertarAsync(DatosNuevaProforma d, CancellationToken ct) { Pasos.Add("insertar"); Documento = d; return Task.CompletedTask; }
        public Task<bool> IncrementarCorrelativoAsync(string e, string t, double n, string o, CancellationToken ct) { Pasos.Add("incrementar"); return Task.FromResult(IncrementoExitoso); }
        public ValueTask DisposeAsync() { Pasos.Add("dispose"); return ValueTask.CompletedTask; }
    }
}
