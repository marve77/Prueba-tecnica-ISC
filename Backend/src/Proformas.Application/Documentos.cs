using System.Globalization;

namespace Proformas.Application;

public sealed record TipoDocumento(string Codigo, string? Descripcion, double? Correlativo, bool Primero);
public sealed record ResumenProforma(string Tipo, string Numero, DateTime? Fecha, string? Cliente, double? Total, string? Estatus);
public sealed record CrearProformaSolicitud(string Tipo, string Numero);
public sealed record ProformaCreada(string Tipo, string Numero);
public sealed record TipoCreacion(string? TipoDoc, string? TipoTran, string? TipoCorre, double Correlativo, bool VerificaCorrelativo, string? BodegaSalida, string? Condicion);
public sealed record DatosNuevaProforma(Sesion Sesion, string Tipo, string Numero, DateTime Fecha, string Hora, string? Bodega, double Cambio, string Identidad, string Condicion);

public interface ICreacionDocumento : IAsyncDisposable
{
    Task<TipoCreacion?> ObtenerTipoAsync(string empresa, string tipo, CancellationToken ct);
    Task<bool> ExisteDocumentoAsync(string empresa, string tipo, string numero, CancellationToken ct);
    Task<bool> ExisteCierreAsync(Sesion sesion, CancellationToken ct);
    Task<double?> ObtenerTipoCambioAsync(string empresa, CancellationToken ct);
    Task InsertarAsync(DatosNuevaProforma documento, CancellationToken ct);
    Task<int> IncrementarCorrelativoAsync(string empresa, string tipo, double numero, string origen, CancellationToken ct);
    Task ConfirmarAsync(CancellationToken ct);
}

public interface IDocumentosRepository
{
    Task<IReadOnlyList<TipoDocumento>> ListarTiposAsync(Sesion sesion, CancellationToken cancellationToken);
    Task<IReadOnlyList<ResumenProforma>> ListarAsync(Sesion sesion, CancellationToken cancellationToken);
    Task<ICreacionDocumento> IniciarCreacionAsync(CancellationToken cancellationToken);
    Task<int> LiberarAsync(Sesion sesion, string tipo, string numero, string identidad, CancellationToken cancellationToken);
}

public sealed class DocumentosService(IDocumentosRepository repository, ParametrosOptions parametros)
{
    public Task<IReadOnlyList<TipoDocumento>> ListarTiposAsync(Sesion sesion, CancellationToken ct) => repository.ListarTiposAsync(sesion, ct);
    public Task<IReadOnlyList<ResumenProforma>> ListarAsync(Sesion sesion, CancellationToken ct) => repository.ListarAsync(sesion, ct);

    public async Task LiberarAsync(Sesion sesion, string tipo, string numero, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(tipo) || tipo.Length > 5 || string.IsNullOrWhiteSpace(numero) || numero.Trim().Length > 10)
            throw new ReglaNegocioException("Tipo o número de documento inválido.");
        var filas = await repository.LiberarAsync(sesion, tipo.Trim(), numero.Trim().PadLeft(10, ' '), Identidad(sesion), ct);
        if (filas != 1) throw new DocumentoSoloLecturaException("No se puede liberar el documento: no está asignado a esta sesión.");
    }

    public async Task<ProformaCreada> CrearAsync(Sesion sesion, CrearProformaSolicitud solicitud, CancellationToken ct)
    {
        var codigo = solicitud.Tipo?.Trim();
        var numero = solicitud.Numero?.Trim();
        if (string.IsNullOrWhiteSpace(codigo) || codigo.Length > 5 || string.IsNullOrWhiteSpace(numero) || numero.Length > 10)
            throw new ReglaNegocioException("El tipo y el número de documento son obligatorios y deben respetar su longitud máxima.");

        await using var transaccion = await repository.IniciarCreacionAsync(ct);
        var tipo = await transaccion.ObtenerTipoAsync(sesion.Empresa, codigo, ct);
        if (tipo is null || tipo.TipoDoc != "COT") throw new ReglaNegocioException("El tipo de documento no es una proforma válida.");
        if (tipo.TipoTran != "SAL") throw new ReglaNegocioException("El tipo de transacción debe ser de salida.");
        if (tipo.TipoCorre != "A" && (numero[0] == '0' || numero.Any(c => c < '0' || c > '9')))
            throw new ReglaNegocioException("El número debe ser numérico y no comenzar con cero.");
        var numeroDb = numero.PadLeft(10, ' ');
        if (await transaccion.ExisteDocumentoAsync(sesion.Empresa, codigo, numeroDb, ct)) throw new ReglaNegocioException("La proforma ya existe; debe abrirla.");
        if (await transaccion.ExisteCierreAsync(sesion, ct)) throw new ReglaNegocioException("El período está cerrado.");
        // Val de VB6 devuelve cero si no hay un prefijo numérico.
        var prefijo = new string(numero.TakeWhile(c => c is >= '0' and <= '9').ToArray());
        var numeroValor = prefijo.Length == 0 ? 0 : double.Parse(prefijo, CultureInfo.InvariantCulture);
        if (tipo.TipoCorre != "A" && numeroValor > tipo.Correlativo) throw new ReglaNegocioException("El número es mayor al correlativo.");
        if (tipo.VerificaCorrelativo && numeroValor < tipo.Correlativo) throw new ReglaNegocioException("El número es menor al correlativo.");
        var cambio = await transaccion.ObtenerTipoCambioAsync(sesion.Empresa, ct);
        if (cambio is null) throw new ReglaNegocioException("La empresa no tiene tipo de cambio configurado.");
        var fecha = DateTime.Now;
        var identidad = Identidad(sesion);
        var condicion = tipo.Condicion is "CON" or "CRE" ? tipo.Condicion : parametros.VPAR_concre;
        await transaccion.InsertarAsync(new DatosNuevaProforma(sesion, codigo, numeroDb, fecha.Date, fecha.ToString("HH:mm:ss"), tipo.BodegaSalida, cambio.Value, identidad, condicion), ct);
        var incrementadas = await transaccion.IncrementarCorrelativoAsync(sesion.Empresa, codigo, numeroValor, identidad, ct);
        if (numeroValor == tipo.Correlativo && incrementadas != 1) throw new DocumentoSoloLecturaException("El correlativo fue modificado por otro usuario.");
        await transaccion.ConfirmarAsync(ct);
        return new ProformaCreada(codigo, numero);
    }

    private static string Identidad(Sesion sesion) => $"WEB|API|{sesion.Usuario}";
}
