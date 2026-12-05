using Proformas.Domain;

namespace Proformas.Application;

public sealed record PrecioLineaSolicitud(string Producto, string Medida, double Cantidad);
public sealed record PrecioMedidaDatos(string Producto, string? Descripcion, string Medida,
    double Equivalencia, double Costo, double Publico, double Escala, double Oferta,
    double Especial, double Mayorista, double UmbralEscala, string? InicioOferta,
    string? FinOferta, string? GrupoRango);
public sealed record PrecioLineaRespuesta(PrecioMedidaDatos Medida, PrecioProductoResultado Precio);
public interface IPreciosLineaRepository
{
    Task<PrecioMedidaDatos?> BuscarAsync(Sesion sesion, string producto, string medida, string? bodega, CancellationToken ct);
}

public sealed class PreciosLineaService(ICabeceraRepository cabeceras, IPreciosLineaRepository precios, ParametrosOptions parametros)
{
    public async Task<PrecioLineaRespuesta> ConsultarAsync(Sesion sesion, string tipo, string numero, PrecioLineaSolicitud solicitud, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(solicitud.Producto) || string.IsNullOrWhiteSpace(solicitud.Medida) ||
            string.IsNullOrWhiteSpace(numero) || numero.Trim().Length > 10 || !double.IsFinite(solicitud.Cantidad))
            throw new ReglaNegocioException("Producto, medida, número y cantidad deben ser válidos.");
        await using var tx = await cabeceras.IniciarAsync(ct);
        var doc = await tx.BuscarAsync(sesion, tipo, numero.Trim().PadLeft(10), ct)
            ?? throw new RecursoNoEncontradoException("La proforma no existe.");
        var cliente = string.IsNullOrWhiteSpace(doc.Cliente) ? null : await tx.ClienteAsync(sesion, doc.Cliente.Trim(), ct);
        var medida = await precios.BuscarAsync(sesion, solicitud.Producto.Trim().ToUpperInvariant(), solicitud.Medida.Trim(), doc.Bodega, ct)
            ?? throw new RecursoNoEncontradoException("Producto o medida de venta no disponible para esta bodega.");
        if (doc.Fecha is null) throw new ReglaNegocioException("La proforma no tiene fecha para resolver el precio.");
        PrecioProductoResultado precio;
        try
        {
            precio = PrecioProducto.Resolver(new(solicitud.Cantidad, doc.Fecha.Value,
                cliente?.TipoPrecio, cliente?.Lista, parametros.VPAR_tipoprecio, parametros.VPAR_lista,
                medida.Publico, medida.Escala, medida.Oferta, medida.Especial, medida.Mayorista,
                medida.UmbralEscala, medida.InicioOferta, medida.FinOferta, medida.GrupoRango));
        }
        catch (NotSupportedException)
        {
            throw new ReglaNegocioException("La resolución de precio por lista, último precio o rango todavía está pendiente de migración.");
        }
        await tx.ConfirmarAsync(ct);
        return new(medida, precio);
    }
}
