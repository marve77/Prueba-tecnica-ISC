using Proformas.Application;
using Xunit;

namespace Proformas.Application.Tests;

public class CreacionTests
{
    private static readonly Sesion Sesion = new("EMP-PRUEBA", "EVALUADOR", 2026, 12);

    [Fact]
    public async Task Crear_usa_numero_formateado_y_confirma_despues_de_insertar_e_incrementar()
    {
        var repo = new RepositorioFalso();
        var servicio = Servicio(repo);
        var resultado = await servicio.CrearAsync(Sesion, new(" COT ", " 1 "), default);
        Assert.Equal(new ProformaCreada("COT", "1"), resultado);
        Assert.Equal("         1", repo.Transaccion.Documento!.Numero);
        Assert.Equal("CON", repo.Transaccion.Documento.Condicion);
        Assert.Equal(new[] { "tipo", "existe", "cierre", "cambio", "insertar", "incrementar", "confirmar", "dispose" }, repo.Transaccion.Pasos);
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
    public async Task Conflicto_al_incrementar_no_confirma_transaccion()
    {
        var repo = new RepositorioFalso();
        repo.Transaccion.Filas = 0;
        await Assert.ThrowsAsync<DocumentoSoloLecturaException>(() => Servicio(repo).CrearAsync(Sesion, new("COT", "1"), default));
        Assert.Contains("insertar", repo.Transaccion.Pasos);
        Assert.DoesNotContain("confirmar", repo.Transaccion.Pasos);
        Assert.Contains("dispose", repo.Transaccion.Pasos);
    }

    [Fact]
    public async Task Numero_menor_permitido_no_obliga_a_incrementar()
    {
        var repo = new RepositorioFalso();
        repo.Transaccion.Tipo = new("COT", "SAL", "N", 2, false, "BOD01", "CON");
        repo.Transaccion.Filas = 0;
        await Servicio(repo).CrearAsync(Sesion, new("COT", "1"), default);
        Assert.Contains("confirmar", repo.Transaccion.Pasos);
    }

    private static DocumentosService Servicio(RepositorioFalso repo) => new(repo, new ParametrosOptions { VPAR_concre = "CON" });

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
        public int Filas { get; set; } = 1;
        public DatosNuevaProforma? Documento { get; private set; }
        public Task<TipoCreacion?> ObtenerTipoAsync(string e, string t, CancellationToken ct) { Pasos.Add("tipo"); return Task.FromResult(Tipo); }
        public Task<bool> ExisteDocumentoAsync(string e, string t, string n, CancellationToken ct) { Pasos.Add("existe"); return Task.FromResult(false); }
        public Task<bool> ExisteCierreAsync(Sesion s, CancellationToken ct) { Pasos.Add("cierre"); return Task.FromResult(Cerrado); }
        public Task<double?> ObtenerTipoCambioAsync(string e, CancellationToken ct) { Pasos.Add("cambio"); return Task.FromResult<double?>(7.8); }
        public Task InsertarAsync(DatosNuevaProforma d, CancellationToken ct) { Pasos.Add("insertar"); Documento = d; return Task.CompletedTask; }
        public Task<int> IncrementarCorrelativoAsync(string e, string t, double n, string o, CancellationToken ct) { Pasos.Add("incrementar"); return Task.FromResult(Filas); }
        public Task ConfirmarAsync(CancellationToken ct) { Pasos.Add("confirmar"); return Task.CompletedTask; }
        public ValueTask DisposeAsync() { Pasos.Add("dispose"); return ValueTask.CompletedTask; }
    }
}
