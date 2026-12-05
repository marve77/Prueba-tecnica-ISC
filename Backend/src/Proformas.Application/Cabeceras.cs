using Proformas.Domain;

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
    public bool Dolares { get; set; }
    public double PorcentajeDescuentoDocumento { get; set; }
}
public sealed record LineaConsulta(int Item, string? Producto, string? Descripcion, string? Medida, double? Cantidad, double? Precio, double? Total);
public sealed record AperturaProforma(Cabecera Cabecera, string Modo, string? Motivo, IReadOnlyList<LineaConsulta> Lineas, ClienteDatos? Cliente, string? Advertencia);
public sealed record TipoApertura(string? TipoDoc, string? TipoTran);
public sealed record ClienteDatos(string Codigo, string? Nombre, string? NitFactura, string? NombreFactura, string? Direccion, int? Vendedor, int? DiasCredito, double? Impuesto1, string? TipoPrecio, string? Lista, string? Categoria);
public sealed record SeleccionarClienteSolicitud(string Cliente);
public sealed record RecalculoCondicionSolicitud(string Condicion, bool ClienteSeleccionado);
public sealed record CabeceraSolicitud(string Cliente, int Vendedor, string Bodega, DateTime Fecha, string Condicion, double TipoCambio, string? NitFactura, string? NombreFactura, string? DireccionEntrega, string? Observaciones, bool ClienteSeleccionado = false, bool ConfirmarFechaFueraPeriodo = false, bool CondicionSeleccionada = false);

public interface ICabeceraTransaccion : IAsyncDisposable
{
    Task<TipoApertura?> ObtenerTipoAsync(Sesion sesion, string tipo, CancellationToken ct);
    Task<Cabecera?> BuscarAsync(Sesion sesion, string tipo, string numero, CancellationToken ct);
    Task<bool> CierreAsync(Sesion sesion, CancellationToken ct);
    Task<IReadOnlyList<LineaConsulta>> LineasAsync(Sesion sesion, string tipo, string numero, CancellationToken ct);
    Task<IReadOnlyList<FilaImpuestoDocumento>> LeerImpuestosAsync(Sesion sesion, string tipo, string numero, CancellationToken ct);
    Task GuardarImpuestosAsync(Sesion sesion, string tipo, string numero, IReadOnlyList<ImpuestoDocumentoCalculado> filas, CancellationToken ct);
    Task<ClienteDatos?> ClienteAsync(Sesion sesion, string cliente, CancellationToken ct);
    Task<int> SeleccionarClienteAsync(Sesion sesion, string tipo, string numero, string cliente, CancellationToken ct);
    Task<bool> VendedorAsync(Sesion sesion, int vendedor, CancellationToken ct);
    Task<string?> NombreVendedorAsync(Sesion sesion, int vendedor, CancellationToken ct);
    Task<bool> BodegaAsync(Sesion sesion, string bodega, CancellationToken ct);
    Task<int> TomarAsync(Sesion sesion, string tipo, string numero, string identidad, CancellationToken ct);
    Task<int> ActualizarAsync(Sesion sesion, string tipo, string numero, string identidad, CabeceraSolicitud datos, ClienteDatos cliente, int dias, DateTime? vencimiento, double impuesto, CancellationToken ct);
    Task ConfirmarAsync(CancellationToken ct);
}
public interface ICabeceraRepository
{
    Task<ICabeceraTransaccion> IniciarAsync(CancellationToken ct);
}

public sealed class CabeceraService(ICabeceraRepository repo, IPermisos permisos, ParametrosOptions parametros)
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
        var tipoDocumento = await tx.ObtenerTipoAsync(sesion, tipo, ct);
        if (tipoDocumento is null || tipoDocumento.TipoDoc != "COT") throw new ReglaNegocioException("El tipo de documento no es una proforma válida.");
        if (tipoDocumento.TipoTran != "SAL") throw new ReglaNegocioException("El tipo de transacción debe ser de salida.");
        var doc = await tx.BuscarAsync(sesion, tipo, num, ct) ?? throw new RecursoNoEncontradoException("La proforma no existe.");
        // El formulario muestra la fecha del documento cuando no hay vencimiento.
        doc.Vencimiento ??= doc.Fecha;
        var motivo = Motivo(doc, await tx.CierreAsync(sesion, ct), Identidad(sesion));
        var advertencia = doc.Estatus is not ("I" or "F" or "A" or "T") && (doc.Anio != sesion.Anio || doc.Mes != sesion.Mes)
            ? $"La proforma corresponde al período {doc.Mes:D2}/{doc.Anio}, diferente al período de proceso {sesion.Mes:D2}/{sesion.Anio}."
            : null;
        if (motivo is null && await tx.TomarAsync(sesion, tipo, num, Identidad(sesion), ct) != 1)
            motivo = "El documento está en uso por otro usuario.";
        await tx.ConfirmarAsync(ct);
        // VB6 marca el documento y después ejecuta el recálculo como operación separada.
        await using var lectura = await repo.IniciarAsync(ct);
        if (motivo is null && permisos.PermiteAcceso(247) && permisos.PermiteAcceso(243) && parametros.VPAR_impu1SR == "S")
        {
            await RecalcularImpuestoAsync(lectura, sesion, tipo, num, doc.Impuesto1 ?? 0, ct);
        }
        var lineas = await lectura.LineasAsync(sesion, tipo, num, ct);
        var cliente = string.IsNullOrWhiteSpace(doc.Cliente) ? null : await lectura.ClienteAsync(sesion, doc.Cliente.Trim(), ct);
        await lectura.ConfirmarAsync(ct);
        doc.Numero = doc.Numero.Trim();
        return new AperturaProforma(doc, motivo is null ? "modificar" : "navegar", motivo, lineas, cliente, advertencia);
    }

    public async Task<ClienteDatos> ClienteAsync(Sesion sesion, string cliente, CancellationToken ct)
    {
        await using var tx = await repo.IniciarAsync(ct);
        var datos = await tx.ClienteAsync(sesion, cliente.Trim().ToUpperInvariant(), ct) ?? throw new RecursoNoEncontradoException("El cliente no existe.");
        if (datos.Categoria is "I01" or "I02" or "I03") throw new ReglaNegocioException("No se puede facturar a este cliente.");
        await tx.ConfirmarAsync(ct);
        return datos;
    }

    public async Task<bool> ExisteVendedorAsync(Sesion sesion, int vendedor, CancellationToken ct)
    {
        await using var tx = await repo.IniciarAsync(ct);
        var existe = await tx.VendedorAsync(sesion, vendedor, ct);
        await tx.ConfirmarAsync(ct);
        return existe;
    }

    public async Task<string?> NombreVendedorAsync(Sesion sesion, int vendedor, CancellationToken ct)
    {
        await using var tx = await repo.IniciarAsync(ct);
        var nombre = await tx.NombreVendedorAsync(sesion, vendedor, ct);
        await tx.ConfirmarAsync(ct);
        return nombre;
    }

    public async Task<bool> ExisteBodegaAsync(Sesion sesion, string bodega, CancellationToken ct)
    {
        await using var tx = await repo.IniciarAsync(ct);
        var existe = await tx.BodegaAsync(sesion, bodega.Trim(), ct);
        await tx.ConfirmarAsync(ct);
        return existe;
    }

    public async Task<ClienteDatos> SeleccionarClienteAsync(Sesion sesion, string tipo, string numero, string cliente, CancellationToken ct)
    {
        var num = Numero(numero);
        if (string.IsNullOrWhiteSpace(cliente)) throw new ReglaNegocioException("El cliente es obligatorio.");
        await using var tx = await repo.IniciarAsync(ct);
        var doc = await tx.BuscarAsync(sesion, tipo, num, ct) ?? throw new RecursoNoEncontradoException("La proforma no existe.");
        var motivo = Motivo(doc, await tx.CierreAsync(sesion, ct), Identidad(sesion));
        if (motivo != null) throw new DocumentoSoloLecturaException(motivo);
        var datos = await tx.ClienteAsync(sesion, cliente.Trim().ToUpperInvariant(), ct) ?? throw new RecursoNoEncontradoException("El cliente no existe.");
        if (datos.Categoria is "I01" or "I02" or "I03") throw new ReglaNegocioException("No se puede facturar a este cliente.");
        await tx.SeleccionarClienteAsync(sesion, tipo, num, datos.Codigo, ct);
        await tx.ConfirmarAsync(ct);
        return datos;
    }

    public async Task<IReadOnlyList<LineaConsulta>> RecalcularCondicionAsync(Sesion sesion, string tipo, string numero, RecalculoCondicionSolicitud solicitud, CancellationToken ct)
    {
        var num = Numero(numero);
        if (solicitud.Condicion is not ("CON" or "CRE")) throw new ReglaNegocioException("La condición debe ser CON o CRE.");
        await using var tx = await repo.IniciarAsync(ct);
        var doc = await tx.BuscarAsync(sesion, tipo, num, ct) ?? throw new RecursoNoEncontradoException("La proforma no existe.");
        var motivo = Motivo(doc, await tx.CierreAsync(sesion, ct), Identidad(sesion));
        if (motivo != null) throw new DocumentoSoloLecturaException(motivo);
        var impuesto = doc.Impuesto1 ?? 0;
        if (solicitud.ClienteSeleccionado && !string.IsNullOrWhiteSpace(doc.Cliente))
            impuesto = (await tx.ClienteAsync(sesion, doc.Cliente.Trim(), ct))?.Impuesto1 ?? 0;
        if (permisos.PermiteAcceso(247) && permisos.PermiteAcceso(243) && parametros.VPAR_impu1SR == "S")
        {
            await RecalcularImpuestoAsync(tx, sesion, tipo, num, impuesto, ct);
        }
        var lineas = await tx.LineasAsync(sesion, tipo, num, ct);
        await tx.ConfirmarAsync(ct);
        return lineas;
    }

    private static async Task RecalcularImpuestoAsync(ICabeceraTransaccion tx, Sesion sesion, string tipo, string num, double porcentaje, CancellationToken ct)
    {
        var filas = await tx.LeerImpuestosAsync(sesion, tipo, num, ct);
        var calculadas = ImpuestoApertura.Recalcular(filas, porcentaje);
        await tx.GuardarImpuestosAsync(sesion, tipo, num, calculadas, ct);
    }

    public async Task ActualizarAsync(Sesion sesion, string tipo, string numero, CabeceraSolicitud datos, CancellationToken ct)
    {
        var num = Numero(numero);
        if (string.IsNullOrWhiteSpace(datos.Cliente)) throw new ReglaNegocioException("El cliente es obligatorio.");
        if (datos.Condicion is not ("CON" or "CRE")) throw new ReglaNegocioException("La condición debe ser CON o CRE.");
        if (datos.TipoCambio < 0 || !double.IsFinite(datos.TipoCambio)) throw new ReglaNegocioException("Tipo de cambio inválido.");
        if (datos.Fecha == default) throw new ReglaNegocioException("La fecha es obligatoria.");
        if (datos.Cliente.Trim().Length > 20 || datos.Bodega?.Trim().Length > 10 || datos.NitFactura?.Length > 20 || datos.NombreFactura?.Length > 200 || datos.DireccionEntrega?.Length > 200 || datos.Observaciones?.Length > 8000) throw new ReglaNegocioException("Un campo supera la longitud permitida.");
        await using var tx = await repo.IniciarAsync(ct);
        var doc = await tx.BuscarAsync(sesion, tipo, num, ct) ?? throw new RecursoNoEncontradoException("La proforma no existe.");
        var motivo = Motivo(doc, await tx.CierreAsync(sesion, ct), Identidad(sesion));
        if (motivo != null) throw new DocumentoSoloLecturaException(motivo);
        if ((datos.Fecha.Year != sesion.Anio || datos.Fecha.Month != sesion.Mes) && !datos.ConfirmarFechaFueraPeriodo)
            throw new ConfirmacionFechaException("La fecha de la proforma es diferente al período de proceso. ¿Desea continuar?");
        var cliente = await tx.ClienteAsync(sesion, datos.Cliente.Trim().ToUpperInvariant(), ct) ?? throw new ReglaNegocioException("El cliente no existe.");
        if (cliente.Categoria is "I01" or "I02" or "I03") throw new ReglaNegocioException("No se puede facturar a este cliente.");
        if (!await tx.VendedorAsync(sesion, datos.Vendedor, ct)) throw new ReglaNegocioException("El vendedor no existe.");
        var cambioCliente = datos.ClienteSeleccionado || !string.Equals(doc.Cliente?.Trim(), cliente.Codigo.Trim(), StringComparison.OrdinalIgnoreCase);
        // Los eventos contado/crédito reasignan días incluso si la condición final
        // coincide con la guardada (por ejemplo, crédito → contado → crédito).
        var cambioCondicion = datos.CondicionSeleccionada || datos.Condicion != doc.Condicion;
        var cambioFecha = datos.Fecha.Date != doc.Fecha?.Date;
        var dias = doc.DiasCredito ?? 0;
        if (cambioCliente || cambioCondicion || (cambioFecha && datos.Condicion == "CRE"))
            dias = datos.Condicion == "CRE" ? cliente.DiasCredito ?? 0 : 0;
        // Ndatos_Change no fue entregado. Para cambios que lo invocan se mantiene
        // el supuesto documentado de sumar los días; si no hay cambios se conserva el vencimiento.
        var vencimiento = cambioCliente || cambioCondicion || cambioFecha
            ? datos.Fecha.Date.AddDays(dias)
            : doc.Vencimiento ?? doc.Fecha;
        var impuesto = cambioCliente ? cliente.Impuesto1 ?? 0 : doc.Impuesto1 ?? 0;
        if (await tx.ActualizarAsync(sesion, tipo, num, Identidad(sesion), datos, cliente, dias, vencimiento, impuesto, ct) != 1) throw new DocumentoSoloLecturaException("El documento cambió o ya no está disponible para edición.");
        await tx.ConfirmarAsync(ct);
    }
}
