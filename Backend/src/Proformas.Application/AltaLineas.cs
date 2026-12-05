using Proformas.Domain;

namespace Proformas.Application;

// Valores actuales de los controles: no implica guardar previamente toda la cabecera.
public sealed record ContextoAltaLinea(string Cliente, string Bodega, DateTime Fecha, string Condicion,
    double TipoCambio, int Vendedor, string NitFactura, string NombreFactura, bool Dolares = false,
    double DescuentoDocumento = 0, bool ClienteSeleccionado = false);
public sealed record PrepararLineaSolicitud(string Producto, ContextoAltaLinea? Contexto = null);
public sealed record AgregarLineaSolicitud(string Producto, string Medida, double Cantidad,
    int Item, ContextoAltaLinea? Contexto = null, string? Descripcion = null, double? Precio = null,
    double Descuento = 0, double? PorcentajeIva = null, bool ConfirmarBajoCosto = false);
public sealed record PermisosCapturaLinea(bool Precio, bool Descripcion, bool Descuento, bool Iva);
public sealed record PreparacionLinea(ProductoAlta Producto, IReadOnlyList<MedidaAlta> Medidas,
    int Item, PermisosCapturaLinea Permisos);
public sealed record ConsultaAltaSolicitud(string Producto, string Medida, double Cantidad, ContextoAltaLinea? Contexto = null);
public sealed record PrecioAltaRespuesta(double Precio, double Flete, double Minimo, string TipoPrecio, string Lista);
public sealed record AltaLineaRespuesta(bool Insertada, int Item, IReadOnlyList<LineaDocumento> Lineas,
    TotalesDocumento Totales, double DescuentoDocumento, IReadOnlyList<string> Advertencias);
public sealed record EstadoAlta(Cabecera Cabecera, bool Cerrado, bool Dolares, double Descuento,
    int MaximoProductos, bool ValidaCf, double MaximoDescuentoDocumento);
public sealed record EmpresaAlta(double IvaAnterior, double IvaActual, DateTime? CambioIva,
    string? ClaveCosto, int? DecimalesCosto);
public sealed record CostosAlta(double Promedio, double Dolares, double Bodega);
public sealed record RangoDescuento(double Inicial, double Final, double Descuento);

public sealed class ProductoAlta
{
    public string Codigo { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public string Tipo { get; set; } = "";
    public string Medida { get; set; } = "";
    public double Iva { get; set; }
    public double MaximoDescuento { get; set; }
    public bool UsaCambio { get; set; }
    public bool Habilitado { get; set; }
    public bool BajoCosto { get; set; }
    public double Escala { get; set; }
    public string? InicioOferta { get; set; }
    public string? FinOferta { get; set; }
    public string CalculoEspecial { get; set; } = "";
    public int DecimalesCantidad { get; set; }
    public bool Exento { get; set; }
    public bool PrecioConTimbre { get; set; }
    public double PorcentajeTimbre { get; set; }
}
public sealed class MedidaAlta
{
    public string Codigo { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public double Equivalencia { get; set; }
    public double Costo { get; set; }
    public double Publico { get; set; }
    public double Escala { get; set; }
    public double Oferta { get; set; }
    public double Especial { get; set; }
    public double Mayorista { get; set; }
    public double PrecioFin { get; set; }
    public double Puntos { get; set; }
    public string TipoPuntos { get; set; } = "";
    public double PrecioIdb { get; set; }
    public double PorcentajeIdb { get; set; }
    public double PrecioIdp { get; set; }
}
public sealed record PrecioListaAlta(double Contado, double Credito, double Precio, double Flete,
    double? Inicial, double? Final, double Minimo, double Oferta, string InicioOferta, string FinOferta);

public interface IAltaLineasRepository
{
    Task<IAltaLineasDatos> AbrirAsync(CancellationToken ct);
}
public interface IAltaLineasDatos : IAsyncDisposable
{
    Task<EstadoAlta?> DocumentoAsync(Sesion sesion, string tipo, string numero, CancellationToken ct);
    Task<IReadOnlyList<LineaDocumento>> LineasAsync(Sesion sesion, string tipo, string numero, CancellationToken ct);
    Task<ProductoAlta?> ProductoAsync(Sesion sesion, string codigo, CancellationToken ct);
    Task<IReadOnlyList<MedidaAlta>> MedidasAsync(Sesion sesion, string producto, string bodega, bool filtrarBodega, bool ordenarEquivalencia, CancellationToken ct);
    Task<ClienteDatos?> ClienteAsync(Sesion sesion, string codigo, CancellationToken ct);
    Task<EmpresaAlta> EmpresaAsync(Sesion sesion, CancellationToken ct);
    Task<CostosAlta> CostosAsync(Sesion sesion, string producto, string bodega, CancellationToken ct);
    Task<IReadOnlyList<PrecioListaAlta>> PreciosListaAsync(Sesion sesion, string lista, string producto, string medida, bool permiso286, bool permiso499, CancellationToken ct);
    Task<IReadOnlyList<RangoDescuento>> DescuentosAsync(Sesion sesion, string tipo, CancellationToken ct);
    Task<bool> InsertarAsync(Sesion sesion, string tipo, string numero, LineaDocumento linea, CancellationToken ct);
    Task ImpuestosAsync(Sesion sesion, string tipo, string numero, IReadOnlyList<LineaDocumento> lineas, CancellationToken ct);
    Task DescuentosAsync(Sesion sesion, string tipo, string numero, IReadOnlyList<LineaDocumento> lineas, CancellationToken ct);
    Task CabeceraPrimeraLineaAsync(Sesion sesion, string tipo, string numero, ContextoAltaLinea contexto, CancellationToken ct);
    Task<MedidaAlta?> MedidaModificacionAsync(Sesion sesion, string producto, string medida, CancellationToken ct);
    Task<int> ActualizarImportesAsync(Sesion sesion, string tipo, string numero, LineaDocumento linea, CancellationToken ct);
    Task<int> ActualizarDescripcionAsync(Sesion sesion, string tipo, string numero, int item, string descripcion, CancellationToken ct);
}

public sealed partial class AltaLineasService(IAltaLineasRepository repo, IPermisos permisos, ParametrosOptions parametros, ResultadosFijosOptions? resultadosFijos = null)
{
    private readonly ResultadosFijosOptions fijos = resultadosFijos ?? new();
    private bool P(int n) => permisos.PermiteAcceso(n);
    public async Task<AltaLineaRespuesta> ConsultarEstadoAsync(Sesion s, string tipo, string numero, CancellationToken ct)
    {
        await using var db = await repo.AbrirAsync(ct);
        var num = Numero(numero);
        var doc = await db.DocumentoAsync(s, tipo, num, ct) ?? throw new RecursoNoEncontradoException("La proforma no existe.");
        var lineas = await db.LineasAsync(s, tipo, num, ct);
        return new(false, 0, lineas, TotalesProforma.Calcular(lineas, P(243), parametros.VPAR_impu1SR == "S"), doc.Descuento, []);
    }
    private static string Numero(string numero) => string.IsNullOrWhiteSpace(numero) || numero.Trim().Length > 10
        ? throw new ReglaNegocioException("Número de proforma inválido.") : numero.Trim().PadLeft(10);
    private static ContextoAltaLinea Contexto(EstadoAlta estado, ContextoAltaLinea? entrada) => entrada ?? new(
        estado.Cabecera.Cliente ?? "", estado.Cabecera.Bodega ?? "", estado.Cabecera.Fecha ?? default,
        estado.Cabecera.Condicion ?? "CON", estado.Cabecera.TipoCambio ?? 0, estado.Cabecera.Vendedor ?? 0,
        estado.Cabecera.NitFactura ?? "", estado.Cabecera.NombreFactura ?? "", estado.Dolares, estado.Descuento);
    private static void ValidarContexto(ContextoAltaLinea c)
    {
        if (c.Cliente is null || c.Bodega is null || c.NitFactura is null || c.NombreFactura is null || c.Fecha == default || c.Condicion is not ("CON" or "CRE") || !double.IsFinite(c.TipoCambio) ||
            c.TipoCambio < 0 || !double.IsFinite(c.DescuentoDocumento) || c.Cliente.Length > 20 ||
            c.Bodega.Length > 10 || c.NitFactura.Length > 20 || c.NombreFactura.Length > 200)
            throw new ReglaNegocioException("Revisa los datos actuales de la cabecera antes de agregar una línea.");
    }
    private static void Editable(EstadoAlta d, Sesion s)
    {
        if (d.Cabecera.Estatus is "A" or "I" or "F" or "T" || d.Cerrado ||
            (!string.IsNullOrWhiteSpace(d.Cabecera.UsuarioEnUso) && d.Cabecera.UsuarioEnUso != s.Identidad))
            throw new DocumentoSoloLecturaException("La proforma está en modo navegar por estado, cierre o uso por otra sesión.");
    }
    private async Task<(EstadoAlta Estado, ContextoAltaLinea Contexto, IReadOnlyList<LineaDocumento> Lineas, ProductoAlta Producto)> PrepararAsync(
        IAltaLineasDatos db, Sesion sesion, string tipo, string num, string codigo, ContextoAltaLinea? contexto, CancellationToken ct)
    {
        var estado = await db.DocumentoAsync(sesion, tipo, num, ct) ?? throw new RecursoNoEncontradoException("La proforma no existe.");
        Editable(estado, sesion);
        var c = Contexto(estado, contexto);
        ValidarContexto(c);
        var lineas = await db.LineasAsync(sesion, tipo, num, ct);
        // TXTABCdatos_KeyPress (10602): total anterior, no el total proyectado.
        var totalActual = TotalesProforma.Calcular(lineas, P(243), parametros.VPAR_impu1SR == "S").Total;
        if (c.NitFactura.ToUpperInvariant() == "CF" && parametros.VPAR_Valida_Monto_CF && estado.ValidaCf &&
            (c.Dolares ? totalActual * c.TipoCambio : totalActual) > 2500)
            throw new ReglaNegocioException("NIT CF: el total actual del documento es mayor a 2,500.");
        if (fijos.Vendedor_NO_HABILITADA) throw new ReglaNegocioException("El vendedor no está habilitado.");
        if ((P(287) || P(648)) && lineas.Any(l => l.Producto == codigo) && !P(648))
            throw new ReglaNegocioException("Producto ya ingresado en el documento.");
        if (lineas.Count + 1 > estado.MaximoProductos) throw new ReglaNegocioException("La proforma se encuentra llena.");
        if (string.IsNullOrWhiteSpace(codigo) || codigo.Length > 25) throw new ReglaNegocioException("Código de producto inválido.");
        var producto = await db.ProductoAsync(sesion, codigo, ct) ?? throw new RecursoNoEncontradoException("El producto no existe.");
        if (!producto.Habilitado) throw new ReglaNegocioException("El producto no está habilitado.");
        if (!fijos.Usuario_PRODaccesoMARCA) throw new ReglaNegocioException("El usuario no tiene acceso al producto por marca.");
        if (!fijos.Usuario_PRODaccesoCLASEUNO) throw new ReglaNegocioException("El usuario no tiene acceso al producto por clasificación uno.");
        if (producto.Tipo == "C" || (!string.IsNullOrWhiteSpace(producto.CalculoEspecial) && producto.CalculoEspecial != "001"))
            throw new ReglaNegocioException("Combos y productos de cálculo especial están fuera del alcance del SPEC.");
        return (estado, c, lineas, producto);
    }
    public async Task<PreparacionLinea> PrepararAsync(Sesion sesion, string tipo, string numero, PrepararLineaSolicitud solicitud, CancellationToken ct)
    {
        await using var db = await repo.AbrirAsync(ct);
        var datos = await PrepararAsync(db, sesion, tipo, Numero(numero), (solicitud.Producto ?? "").Trim().ToUpperInvariant(), solicitud.Contexto, ct);
        var medidas = await db.MedidasAsync(sesion, datos.Producto.Codigo, datos.Contexto.Bodega, P(382), P(383), ct);
        if (medidas.Count == 0) throw new ReglaNegocioException("El producto no tiene medida de venta definida.");
        return new(datos.Producto, medidas, datos.Lineas.Count == 0 ? 1 : datos.Lineas.Max(l => l.Item) + 1,
            new(P(5), !P(212), !P(275), !P(452)));
    }
    private async Task<PrecioAltaRespuesta> PrecioAsync(IAltaLineasDatos db, Sesion s, ProductoAlta p, MedidaAlta m,
        ContextoAltaLinea c, double cantidad, CancellationToken ct, string? tipoFijado = null, string? listaFijada = null)
    {
        var cliente = await db.ClienteAsync(s, c.Cliente, ct);
        var tipo = tipoFijado ?? cliente?.TipoPrecio ?? parametros.VPAR_tipoprecio;
        var lista = listaFijada ?? cliente?.Lista ?? parametros.VPAR_lista;
        if (tipo == "F") throw new ReglaNegocioException("El historial de precios está fuera del alcance del SPEC.");
        if (tipo is "L" or "LO")
        {
            var filas = await db.PreciosListaAsync(s, lista, p.Codigo, m.Codigo, P(286), P(499), ct);
            double precio = 0, flete = 0, minimo = 0;
            foreach (var f in filas)
            {
                if (!P(286) && !(cantidad >= f.Inicial && cantidad <= f.Final)) continue;
                var factor = c.Condicion == "CRE" ? f.Credito : f.Contado;
                if (factor == 0) factor = 1;
                if (!string.IsNullOrWhiteSpace(f.InicioOferta) && !string.IsNullOrWhiteSpace(f.FinOferta))
                {
                    if (!DateTime.TryParse(f.InicioOferta, out var inicio) || !DateTime.TryParse(f.FinOferta, out var fin))
                        throw new ReglaNegocioException("Fechas de oferta de lista inválidas; pendiente caracterizar CVDate con la cultura del VB6.");
                    if (c.Fecha.Date >= inicio.Date && c.Fecha.Date <= fin.Date) { precio = minimo = f.Oferta; tipo = "LO"; }
                    else { precio = f.Precio * factor; minimo = f.Minimo * factor; }
                }
                else { precio = f.Precio * factor; minimo = f.Minimo * factor; }
                flete = f.Flete;
            }
            return new(precio, flete, minimo, tipo, lista);
        }
        var resultado = PrecioProducto.Resolver(new(cantidad, c.Fecha, tipo, lista, parametros.VPAR_tipoprecio,
            parametros.VPAR_lista, m.Publico, m.Escala, m.Oferta, m.Especial, m.Mayorista, p.Escala, p.InicioOferta, p.FinOferta));
        return new(resultado.Precio, 0, 0, resultado.TipoPrecio, resultado.Lista ?? "");
    }
    public async Task<PrecioAltaRespuesta> ConsultarPrecioAsync(Sesion s, string tipo, string numero, ConsultaAltaSolicitud solicitud, CancellationToken ct)
    {
        if (!double.IsFinite(solicitud.Cantidad)) throw new ReglaNegocioException("Cantidad inválida.");
        await using var db = await repo.AbrirAsync(ct);
        var d = await PrepararAsync(db, s, tipo, Numero(numero), (solicitud.Producto ?? "").Trim().ToUpperInvariant(), solicitud.Contexto, ct);
        var medidas = await db.MedidasAsync(s, d.Producto.Codigo, d.Contexto.Bodega, P(382), P(383), ct);
        var m = medidas.FirstOrDefault(m => m.Codigo == solicitud.Medida?.Trim()) ?? throw new RecursoNoEncontradoException("Medida de venta no definida.");
        return await PrecioAsync(db, s, d.Producto, m, d.Contexto, solicitud.Cantidad, ct);
    }
    public async Task<AltaLineaRespuesta> AgregarAsync(Sesion s, string tipo, string numero, AgregarLineaSolicitud solicitud, CancellationToken ct)
    {
        if (parametros.Par_Emp_PAIS != "GT" || !P(243))
            throw new ReglaNegocioException("El motor de alta implementado corresponde al escenario GT con permiso 243; las otras ramas están pendientes.");
        if (!double.IsFinite(solicitud.Cantidad) || !double.IsFinite(solicitud.Descuento) || solicitud.Item < 1 ||
            solicitud.Descripcion?.Length > 1000 || string.IsNullOrWhiteSpace(solicitud.Medida) || solicitud.Medida.Length > 10 ||
            solicitud.Precio is double pr && !double.IsFinite(pr) || solicitud.PorcentajeIva is double pi && !double.IsFinite(pi))
            throw new ReglaNegocioException("Los datos de la línea no son válidos.");
        var num = Numero(numero);
        await using var db = await repo.AbrirAsync(ct);
        var d = await PrepararAsync(db, s, tipo, num, (solicitud.Producto ?? "").Trim().ToUpperInvariant(), solicitud.Contexto, ct);
        var p = d.Producto; var c = d.Contexto;
        var medidas = await db.MedidasAsync(s, p.Codigo, c.Bodega, P(382), P(383), ct);
        var m = medidas.FirstOrDefault(m => m.Codigo == solicitud.Medida.Trim()) ?? throw new RecursoNoEncontradoException("Medida de venta no definida.");
        var precio = await PrecioAsync(db, s, p, m, c, solicitud.Cantidad, ct);
        if (solicitud.Precio.HasValue && !P(5)) throw new ReglaNegocioException("El permiso 5 no permite cambiar manualmente el precio.");
        if (solicitud.Descuento != 0 && P(275)) throw new ReglaNegocioException("El descuento de producto no es editable.");
        if (solicitud.Descripcion != null && solicitud.Descripcion != p.Descripcion && P(212)) throw new ReglaNegocioException("La descripción no es editable.");
        if (solicitud.PorcentajeIva.HasValue && solicitud.PorcentajeIva != p.Iva && P(452)) throw new ReglaNegocioException("El porcentaje de IVA no es editable.");
        var precioBase = solicitud.Precio ?? precio.Precio;
        if (precioBase < 0 && !P(248)) throw new ReglaNegocioException("Precio del producto inválido: falta permiso 248 para valores negativos.");
        if (solicitud.Descuento < 0) throw new ReglaNegocioException("Porcentaje de descuento inválido.");
        var empresa = await db.EmpresaAsync(s, ct);
        var costos = await db.CostosAsync(s, p.Codigo, c.Bodega, ct);
        double factor;
        try { factor = ReglasAltaLinea.FactorCambio(p.UsaCambio, c.Dolares, c.TipoCambio); }
        catch (InvalidOperationException ex) { throw new ReglaNegocioException(ex.Message); }
        var factorIva = 1 + ((empresa.CambioIva.HasValue && c.Fecha < empresa.CambioIva) ? empresa.IvaAnterior : empresa.IvaActual) / 100;
        if (factorIva == 0) throw new ReglaNegocioException("Los parámetros de IVA producen una división entre cero.");
        var timbrePor = p.Tipo == "U" ? p.PorcentajeTimbre : 0;
        if (p.PrecioConTimbre && timbrePor != 0)
            precioBase = NumerosVb6.Formato(precioBase - precioBase / (factorIva + timbrePor) * timbrePor, parametros.VPAR_decimalPRE);
        // NUMabcdatos_KeyPress pasa PARflete=0 aunque BUSCA_PrecioProducto devuelva flete de lista.
        var venta = NumerosVb6.Formato(precioBase * factor, parametros.VPAR_decimalPRE);
        var costo = NumerosVb6.Formato(m.Costo * factor, 5);
        var cliente = await db.ClienteAsync(s, c.Cliente, ct);
        var impuesto = c.ClienteSeleccionado ? cliente?.Impuesto1 ?? 0 : d.Estado.Cabecera.Impuesto1 ?? 0;
        var resultado = ImportesLineaGt.Alta(new(solicitud.Cantidad, m.Equivalencia, venta, costo, solicitud.Descuento,
            c.DescuentoDocumento, p.MaximoDescuento, solicitud.PorcentajeIva ?? p.Iva, impuesto, precio.TipoPrecio, p.Tipo),
            P(542), P(543), P(243), P(247), parametros.VPAR_impu1SR == "S");
        if (new[] { factor, venta, costo, resultado.Total, resultado.CantidadInventario, resultado.Iva, resultado.Impuesto1 }.Any(v => !double.IsFinite(v)))
            throw new ReglaNegocioException("Los importes exceden el rango numérico permitido.");
        if (ReglasAltaLinea.RequiereClaveDescuento(p.MaximoDescuento, resultado, P(543)))
            throw new ReglaNegocioException("Falta autorización de descuento de producto: VB6 compara contra el máximo residual después de 543.");
        var promedio = NumerosVb6.Formato(costos.Promedio, empresa.DecimalesCosto ?? 5);
        var costoDolar = NumerosVb6.Formato(costos.Dolares, empresa.DecimalesCosto ?? 5);
        if (venta < 0 && promedio > 0) promedio = -promedio;
        var costoComparacion = parametros.VPAR_costo == "PROMEDIO"
            ? (c.Dolares ? (p.UsaCambio ? costoDolar : promedio / c.TipoCambio) : promedio) * m.Equivalencia
            : resultado.CostoUnitario;
        if (solicitud.Cantidad != 0 && p.Tipo is not ("E" or "G" or "L") && !p.BajoCosto &&
            NumerosVb6.Formato(resultado.Total / solicitud.Cantidad, 2) < NumerosVb6.Formato(costoComparacion, 2))
        {
            if (!string.IsNullOrWhiteSpace(empresa.ClaveCosto)) throw new ReglaNegocioException("Falta autorización de precio menor al costo; el SPEC no permite implementar claves.");
            if (!solicitud.ConfirmarBajoCosto) throw new ConfirmacionCostoException("El precio total unitario es menor al costo. ¿Deseas continuar?");
        }
        if (precio.TipoPrecio is "L" or "LO" && p.Tipo != "L")
        {
            var neto = solicitud.Cantidad == 0 ? 0 : (resultado.Total - resultado.Iva - (parametros.VPAR_impu1SR == "S" ? resultado.Impuesto1 : -resultado.Impuesto1)) / solicitud.Cantidad;
            if (NumerosVb6.Formato(neto, parametros.VPAR_decimalPRE) < NumerosVb6.Formato(precio.Minimo * factor, parametros.VPAR_decimalPRE))
                throw new ReglaNegocioException("Precio no válido: menor al mínimo de la lista.");
        }
        var precioFin = NumerosVb6.Formato(m.PrecioFin * factor, parametros.VPAR_decimalPRE);
        if (venta < 0 && precioFin > 0) precioFin = -precioFin;
        var l = new LineaDocumento {
            Item = solicitud.Item, Producto = p.Codigo, Descripcion = solicitud.Descripcion ?? p.Descripcion, Medida = m.Codigo,
            Bodega = c.Bodega, TipoProducto = p.Tipo, TipoPrecio = precio.TipoPrecio, Lista = precio.Lista,
            Cantidad = solicitud.Cantidad, Equivalencia = m.Equivalencia, CantidadInventario = resultado.CantidadInventario,
            Precio = venta, PrecioBase = precioBase, PrecioOriginal = solicitud.Precio ?? precio.Precio, PrecioMinimo = precio.Minimo,
            TipoCambio = factor, Subtotal = resultado.Subtotal, PorcentajeDescuentoProducto = resultado.PorcentajeDescuentoProducto,
            DescuentoProducto = resultado.DescuentoProducto, SubtotalProducto = resultado.SubtotalProducto,
            PorcentajeDescuentoDocumento = resultado.PorcentajeDescuentoDocumento, DescuentoDocumento = resultado.DescuentoDocumento,
            DescuentoTotal = resultado.DescuentoTotal, PorcentajeIva = solicitud.PorcentajeIva ?? p.Iva, Iva = resultado.Iva,
            Impuesto1 = resultado.Impuesto1, Total = resultado.Total, Costo = resultado.CostoUnitario, TotalCosto = resultado.TotalCosto,
            CostoInventario = promedio, TotalCostoInventario = NumerosVb6.Formato(resultado.CantidadInventario * promedio, 2),
            CostoInventarioDolares = costoDolar, TotalCostoInventarioDolares = NumerosVb6.Formato(resultado.CantidadInventario * costoDolar, 2),
            CostoBodega = costos.Bodega, TotalCostoBodega = NumerosVb6.Formato(resultado.CantidadInventario * costos.Bodega, 2),
            PrecioFin = precioFin,
            TotalPrecioFin = NumerosVb6.Formato(solicitud.Cantidad * precioFin - resultado.DescuentoTotal, 2),
            Flete = 0, Puntos = ReglasAltaLinea.Puntos(p.Tipo, m.TipoPuntos, m.Puntos, solicitud.Cantidad, venta, resultado.Total, factorIva),
            PrecioIdb = m.PrecioIdb, PorcentajeIdb = m.PorcentajeIdb, ValorIdb = m.PrecioIdb > 0 ? NumerosVb6.Formato(solicitud.Cantidad * m.PrecioIdb * m.PorcentajeIdb / 100, 2) : 0,
            ImpuestoCombustible = c.Dolares && !p.UsaCambio ? NumerosVb6.Formato(m.PrecioIdp / c.TipoCambio, 2) : m.PrecioIdp,
            PorcentajeTimbre = timbrePor, Timbre = timbrePor == 0 ? 0 : NumerosVb6.Formato(NumerosVb6.Formato(resultado.Total / factorIva, 2) * timbrePor, 2),
            MaximoDescuento = p.MaximoDescuento, Exento = p.Exento
        };
        var insertada = await db.InsertarAsync(s, tipo, num, l, ct);
        var avisos = new List<string>();
        if (!insertada) avisos.Add("El ítem ya existía: AGREGAproducto no inserta otra fila y devuelve éxito. No se reintentó con otro ítem.");
        try
        {
            var recalculo = await RecalcularAsync(db, s, tipo, num, d.Estado, c, impuesto, avisos, ct);
            return new(insertada, l.Item, recalculo.Lineas, recalculo.Totales, recalculo.Descuento, avisos);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        { throw new AltaParcialException("La línea ya existe en la base, pero falló el recálculo posterior. Actualiza las líneas antes de continuar; no vuelvas a crearla.", ex); }
    }

    private async Task<(IReadOnlyList<LineaDocumento> Lineas, TotalesDocumento Totales, double Descuento)> RecalcularAsync(
        IAltaLineasDatos db, Sesion s, string tipo, string num, EstadoAlta estado, ContextoAltaLinea c, double impuesto, List<string> avisos, CancellationToken ct)
    {
        var lineas = await db.LineasAsync(s, tipo, num, ct);
        if (P(247))
        {
            var subtotal = lineas.Where(l => l.Iva > 0).Sum(l => l.SubtotalProducto - l.DescuentoDocumento);
            lineas = lineas.Select(l => TotalesProforma.RecalcularImpuesto(l, subtotal >= 100, impuesto, parametros.VPAR_impu1SR == "S")).ToArray();
            await db.ImpuestosAsync(s, tipo, num, lineas.Where(l => subtotal < 100 || l.Iva > 0).ToArray(), ct);
        }
        var porcentaje = c.DescuentoDocumento;
        if (P(198))
        {
            var rangos = await db.DescuentosAsync(s, tipo, ct);
            // VerificaTotal(0) puede aplicar primero un rango de cero. Después evalúa SubtotalDoc.
            if (rangos.Count > 0)
            {
                foreach (var total in new[] { 0d, lineas.Sum(l => l.Subtotal) })
                {
                    var rango = rangos.FirstOrDefault(r => total >= r.Inicial && total <= r.Final);
                    if (rango is null) continue;
                    if (rango.Descuento > estado.MaximoDescuentoDocumento)
                    { avisos.Add("Línea guardada; descuento automático no aplicado: falta autorización de descuento de documento."); continue; }
                    var candidatas = lineas.Select(l => TotalesProforma.AplicarDescuento(l, rango.Descuento, impuesto, P(542), P(543), P(243), P(247), parametros.VPAR_impu1SR == "S")).ToArray();
                    if (candidatas.Any(l => l.Cantidad == 0 || NumerosVb6.Formato(l.Total / l.Cantidad, 5) < l.Costo))
                    { avisos.Add("Línea guardada; descuento automático revertido por cantidad cero o precio menor al costo (ACTUALIZAdescuentoproductos)."); continue; }
                    await db.DescuentosAsync(s, tipo, num, candidatas, ct);
                    lineas = candidatas; porcentaje = rango.Descuento;
                }
            }
        }
        if (lineas.Count == 1) await db.CabeceraPrimeraLineaAsync(s, tipo, num, c, ct);
        return (lineas, TotalesProforma.Calcular(lineas, P(243), parametros.VPAR_impu1SR == "S"), porcentaje);
    }
}
