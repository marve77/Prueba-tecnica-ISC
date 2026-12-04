namespace Proformas.Application;

public sealed class Cabecera
{
    public string Tipo { get; set; } = "";
    public string Numero { get; set; } = "";
    public int Anio { get; set; }
    public int Mes { get; set; }
    public string? Estatus { get; set; }
    public string? UsuarioEnUso { get; set; }
    public DateTime? Fecha { get; set; }
    public DateTime? Vencimiento { get; set; }
    public string? Cliente { get; set; }
    public string? NitFactura { get; set; }
    public string? NombreFactura { get; set; }
    public string? Bodega { get; set; }
    public int? Vendedor { get; set; }
    public int? DiasCredito { get; set; }
    public string? Condicion { get; set; }
    public double? TipoCambio { get; set; }
    public double? Impuesto1 { get; set; }
    public double? Total { get; set; }
    public string? DireccionEntrega { get; set; }
    public string? Observaciones { get; set; }
}
public sealed record LineaConsulta(int Item, string? Producto, string? Descripcion, string? Medida, double? Cantidad, double? Precio, double? Total);
public sealed record AperturaProforma(Cabecera Cabecera, string Modo, string? Motivo, IReadOnlyList<LineaConsulta> Lineas);
public sealed record ClienteDatos(string Codigo, string? Nombre, string? NitFactura, string? NombreFactura, string? Direccion, int? Vendedor, int? DiasCredito, double? Impuesto1, string? TipoPrecio, string? Lista, string? Categoria);
public sealed record CabeceraSolicitud(string Cliente, int Vendedor, string Bodega, DateTime Fecha, string Condicion, double TipoCambio, string? NitFactura, string? NombreFactura, string? DireccionEntrega, string? Observaciones);

public interface ICabeceraTransaccion : IAsyncDisposable
{
    Task<Cabecera?> BuscarAsync(Sesion sesion, string tipo, string numero, CancellationToken ct);
    Task<bool> CierreAsync(Sesion sesion, CancellationToken ct);
    Task<IReadOnlyList<LineaConsulta>> LineasAsync(Sesion sesion, string tipo, string numero, CancellationToken ct);
    Task<ClienteDatos?> ClienteAsync(Sesion sesion, string cliente, CancellationToken ct);
    Task<bool> VendedorAsync(Sesion sesion, int vendedor, CancellationToken ct);
    Task<bool> BodegaAsync(Sesion sesion, string bodega, CancellationToken ct);
    Task<int> TomarAsync(Sesion sesion, string tipo, string numero, string identidad, CancellationToken ct);
    Task<int> ActualizarAsync(Sesion sesion, string tipo, string numero, string identidad, CabeceraSolicitud datos, ClienteDatos cliente, int dias, CancellationToken ct);
    Task ConfirmarAsync(CancellationToken ct);
}
public interface ICabeceraRepository
{
    Task<ICabeceraTransaccion> IniciarAsync(CancellationToken ct);
}

public sealed class CabeceraService(ICabeceraRepository repo)
{
    private static string Identidad(Sesion sesion) => sesion.Identidad;
    private static string Numero(string numero) => string.IsNullOrWhiteSpace(numero) || numero.Trim().Length > 10
        ? throw new ReglaNegocioException("Número de documento inválido.") : numero.Trim().PadLeft(10, ' ');
    private static string? Motivo(Cabecera doc, bool cierre, string identidad)
    {
        if (doc.Estatus == "A") return "La proforma está anulada.";
        if (doc.Estatus is "I" or "F" or "T") return "El estado del documento solo permite consulta.";
        if (cierre) return "El período está cerrado.";
        if (!string.IsNullOrWhiteSpace(doc.UsuarioEnUso) && doc.UsuarioEnUso != identidad) return "El documento está en uso por otro usuario.";
        return null;
    }

    public async Task<AperturaProforma> AbrirAsync(Sesion sesion, string tipo, string numero, CancellationToken ct)
    {
        var num = Numero(numero);
        await using var tx = await repo.IniciarAsync(ct);
        var doc = await tx.BuscarAsync(sesion, tipo, num, ct) ?? throw new RecursoNoEncontradoException("La proforma no existe.");
        // El formulario muestra la fecha del documento cuando no hay vencimiento.
        doc.Vencimiento ??= doc.Fecha;
        var motivo = Motivo(doc, await tx.CierreAsync(sesion, ct), Identidad(sesion));
        if (motivo is null && await tx.TomarAsync(sesion, tipo, num, Identidad(sesion), ct) != 1)
            motivo = "El documento está en uso por otro usuario.";
        var lineas = await tx.LineasAsync(sesion, tipo, num, ct);
        await tx.ConfirmarAsync(ct);
        doc.Numero = doc.Numero.Trim();
        return new AperturaProforma(doc, motivo is null ? "modificar" : "navegar", motivo, lineas);
    }

    public async Task<ClienteDatos> ClienteAsync(Sesion sesion, string cliente, CancellationToken ct)
    {
        await using var tx = await repo.IniciarAsync(ct);
        var datos = await tx.ClienteAsync(sesion, cliente.Trim().ToUpperInvariant(), ct) ?? throw new RecursoNoEncontradoException("El cliente no existe.");
        if (datos.Categoria is "I01" or "I02" or "I03") throw new ReglaNegocioException("No se puede facturar a este cliente.");
        await tx.ConfirmarAsync(ct);
        return datos;
    }

    public async Task ActualizarAsync(Sesion sesion, string tipo, string numero, CabeceraSolicitud datos, CancellationToken ct)
    {
        var num = Numero(numero);
        if (string.IsNullOrWhiteSpace(datos.Cliente) || string.IsNullOrWhiteSpace(datos.Bodega)) throw new ReglaNegocioException("El cliente y la bodega son obligatorios.");
        if (datos.Condicion is not ("CON" or "CRE")) throw new ReglaNegocioException("La condición debe ser CON o CRE.");
        if (datos.TipoCambio < 0 || !double.IsFinite(datos.TipoCambio)) throw new ReglaNegocioException("Tipo de cambio inválido.");
        if (datos.Fecha == default) throw new ReglaNegocioException("La fecha es obligatoria.");
        if (datos.Cliente.Trim().Length > 20 || datos.Bodega.Trim().Length > 10 || datos.NitFactura?.Length > 20 || datos.NombreFactura?.Length > 200 || datos.DireccionEntrega?.Length > 200 || datos.Observaciones?.Length > 8000) throw new ReglaNegocioException("Un campo supera la longitud permitida.");
        await using var tx = await repo.IniciarAsync(ct);
        var doc = await tx.BuscarAsync(sesion, tipo, num, ct) ?? throw new RecursoNoEncontradoException("La proforma no existe.");
        var motivo = Motivo(doc, await tx.CierreAsync(sesion, ct), Identidad(sesion));
        if (motivo != null || doc.UsuarioEnUso != Identidad(sesion)) throw new DocumentoSoloLecturaException(motivo ?? "Abra la proforma para modificarla.");
        var cliente = await tx.ClienteAsync(sesion, datos.Cliente.Trim().ToUpperInvariant(), ct) ?? throw new ReglaNegocioException("El cliente no existe.");
        if (cliente.Categoria is "I01" or "I02" or "I03") throw new ReglaNegocioException("No se puede facturar a este cliente.");
        if (!await tx.VendedorAsync(sesion, datos.Vendedor, ct)) throw new ReglaNegocioException("El vendedor no existe.");
        if (!await tx.BodegaAsync(sesion, datos.Bodega.Trim(), ct)) throw new ReglaNegocioException("La bodega no existe.");
        var dias = datos.Condicion == "CRE" ? cliente.DiasCredito ?? 0 : 0;
        if (await tx.ActualizarAsync(sesion, tipo, num, Identidad(sesion), datos, cliente, dias, ct) != 1) throw new DocumentoSoloLecturaException("El documento cambió o ya no está disponible para edición.");
        await tx.ConfirmarAsync(ct);
    }
}
