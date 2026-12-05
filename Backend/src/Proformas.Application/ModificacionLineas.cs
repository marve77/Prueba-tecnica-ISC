using Proformas.Domain;

namespace Proformas.Application;

public sealed record PrepararModificacionSolicitud(ContextoAltaLinea? Contexto = null);
// Índices originales de Numabcdatos: 2 cantidad, 7 descuento, 16 precio base,
// 17 factor de cambio de la línea y 19 IVA. Se conserva el orden de los eventos.
public sealed record CambioCampoLinea(int Campo, double Valor);
public sealed record ModificarLineaSolicitud(IReadOnlyList<CambioCampoLinea>? Cambios,
    string? Descripcion = null, ContextoAltaLinea? Contexto = null, bool ConfirmarBajoCosto = false);
public sealed record PermisosModificacionLinea(bool Precio, bool Descripcion, bool Descuento, bool Iva, bool Cambio);
public sealed record VistaModificacionLinea(LineaDocumento Linea, PermisosModificacionLinea Permisos);
public sealed record ModificacionLineaRespuesta(bool Actualizada, int Item, IReadOnlyList<LineaDocumento> Lineas,
    TotalesDocumento Totales, double DescuentoDocumento, IReadOnlyList<string> Advertencias);

// Mismo servicio/conexión y recálculo de alta, con un flujo de edición independiente.
public sealed partial class AltaLineasService
{
    private PermisosModificacionLinea PermisosEdicion(ProductoAlta p) =>
        new(P(5), !P(212), !P(275) && !P(542) && !P(543), !P(452), p.UsaCambio);

    private async Task<(EstadoAlta Estado, ContextoAltaLinea Contexto, LineaDocumento Linea, ProductoAlta Producto)> CargarEdicionAsync(
        IAltaLineasDatos db, Sesion s, string tipo, string num, int item, ContextoAltaLinea? contexto, CancellationToken ct)
    {
        if (parametros.Par_Emp_PAIS != "GT" || !P(243))
            throw new ReglaNegocioException("La modificación implementada corresponde al escenario GT con permiso 243.");
        if (item < 1) throw new ReglaNegocioException("Ítem de línea inválido.");
        var estado = await db.DocumentoAsync(s, tipo, num, ct) ?? throw new RecursoNoEncontradoException("La proforma no existe.");
        Editable(estado, s);
        var c = Contexto(estado, contexto);
        ValidarContexto(c);
        var linea = (await db.LineasAsync(s, tipo, num, ct)).FirstOrDefault(l => l.Item == item)
            ?? throw new RecursoNoEncontradoException("El ítem no existe en la proforma.");
        var p = await db.ProductoAsync(s, linea.Producto, ct)
            ?? throw new RecursoNoEncontradoException("Código de producto no definido.");
        if (p.Tipo == "C") throw new ReglaNegocioException("No puede modificar un producto de tipo combo.");
        if (!string.IsNullOrWhiteSpace(p.CalculoEspecial) && p.CalculoEspecial != "001")
            throw new ReglaNegocioException("Los productos de cálculo especial están fuera del alcance del SPEC.");
        // BtnModificar: ToolTipText = Mid(TIPOCLIE,1,1) & LISTA; LO termina como L.
        linea = linea with { TipoPrecio = linea.TipoPrecio.Length > 0 ? linea.TipoPrecio[..1] : "" };
        return (estado, c, linea, p);
    }

    public async Task<VistaModificacionLinea> PrepararModificacionAsync(Sesion s, string tipo, string numero, int item,
        PrepararModificacionSolicitud solicitud, CancellationToken ct)
    {
        await using var db = await repo.AbrirAsync(ct);
        var d = await CargarEdicionAsync(db, s, tipo, Numero(numero), item, solicitud.Contexto, ct);
        return new(d.Linea, PermisosEdicion(d.Producto));
    }

    private async Task<double> ImpuestoEdicionAsync(IAltaLineasDatos db, Sesion s, EstadoAlta estado, ContextoAltaLinea c, CancellationToken ct) =>
        c.ClienteSeleccionado ? (await db.ClienteAsync(s, c.Cliente, ct))?.Impuesto1 ?? 0 : estado.Cabecera.Impuesto1 ?? 0;

    private async Task<LineaDocumento> AplicarCambiosAsync(IAltaLineasDatos db, Sesion s, LineaDocumento inicial,
        ProductoAlta p, ContextoAltaLinea c, double impuesto, ModificarLineaSolicitud solicitud, CancellationToken ct)
    {
        if (solicitud.Descripcion?.Length > 1000) throw new ReglaNegocioException("La descripción excede 1,000 caracteres.");
        if (P(212) && solicitud.Descripcion != null && solicitud.Descripcion != inicial.Descripcion)
            throw new ReglaNegocioException("La descripción no es editable.");
        var linea = inicial;
        var permisosEdicion = PermisosEdicion(p);
        foreach (var cambio in solicitud.Cambios ?? [])
        {
            if (cambio is null || !double.IsFinite(cambio.Valor)) throw new ReglaNegocioException("Valor numérico inválido.");
            switch (cambio.Campo)
            {
                case 2:
                    if (cambio.Valor <= 0) throw new ReglaNegocioException("Cantidad del producto inválida.");
                    linea = linea with { Cantidad = cambio.Valor };
                    var m = await db.MedidaModificacionAsync(s, linea.Producto, linea.Medida, ct);
                    if (m is null) linea = linea with { PrecioBase = 0 }; // LostFocus: falla BUSCA_PrecioProducto.
                    else
                    {
                        var precio = await PrecioAsync(db, s, p, m, c, linea.Cantidad, ct);
                        linea = linea with { Equivalencia = m.Equivalencia,
                            Costo = NumerosVb6.Formato(m.Costo * linea.TipoCambio, 5),
                            PrecioBase = P(201) ? linea.PrecioBase : precio.Precio };
                    }
                    break;
                case 16:
                    if (!permisosEdicion.Precio) throw new ReglaNegocioException("El permiso 5 no permite cambiar manualmente el precio.");
                    linea = linea with { PrecioBase = cambio.Valor };
                    break;
                case 17:
                    if (!permisosEdicion.Cambio) throw new ReglaNegocioException("El factor de cambio de este producto no es editable.");
                    linea = linea with { TipoCambio = cambio.Valor };
                    break;
                case 7:
                    if (!permisosEdicion.Descuento) throw new ReglaNegocioException("El descuento está en solo lectura por los permisos 275, 542 o 543.");
                    if (cambio.Valor < 0) throw new ReglaNegocioException("Porcentaje de descuento inválido.");
                    linea = linea with { PorcentajeDescuentoProducto = cambio.Valor };
                    break;
                case 19:
                    if (!permisosEdicion.Iva) throw new ReglaNegocioException("El porcentaje de IVA no es editable.");
                    linea = linea with { PorcentajeIva = cambio.Valor };
                    break;
                default: throw new ReglaNegocioException("Campo no editable en la modificación de línea.");
            }
            linea = ImportesLineaGt.RecalcularModificacion(linea, cambio.Campo, impuesto, parametros.VPAR_decimalPRE,
                P(243), P(247), parametros.VPAR_impu1SR == "S");
            if (new[] { linea.Precio, linea.CantidadInventario, linea.Subtotal, linea.TotalCosto, linea.DescuentoTotal,
                linea.Iva, linea.Impuesto1, linea.Total }.Any(v => !double.IsFinite(v)))
                throw new ReglaNegocioException("Los importes exceden el rango numérico permitido.");
        }
        return linea with { Descripcion = solicitud.Descripcion ?? linea.Descripcion };
    }

    public async Task<VistaModificacionLinea> CalcularModificacionAsync(Sesion s, string tipo, string numero, int item,
        ModificarLineaSolicitud solicitud, CancellationToken ct)
    {
        await using var db = await repo.AbrirAsync(ct);
        var d = await CargarEdicionAsync(db, s, tipo, Numero(numero), item, solicitud.Contexto, ct);
        var impuesto = await ImpuestoEdicionAsync(db, s, d.Estado, d.Contexto, ct);
        var linea = await AplicarCambiosAsync(db, s, d.Linea, d.Producto, d.Contexto, impuesto, solicitud, ct);
        return new(linea, PermisosEdicion(d.Producto));
    }

    public async Task<ModificacionLineaRespuesta> ModificarAsync(Sesion s, string tipo, string numero, int item,
        ModificarLineaSolicitud solicitud, CancellationToken ct)
    {
        var num = Numero(numero);
        await using var db = await repo.AbrirAsync(ct);
        var d = await CargarEdicionAsync(db, s, tipo, num, item, solicitud.Contexto, ct);
        var impuesto = await ImpuestoEdicionAsync(db, s, d.Estado, d.Contexto, ct);
        var l = await AplicarCambiosAsync(db, s, d.Linea, d.Producto, d.Contexto, impuesto, solicitud, ct);
        // BTNabcejecutar consulta otra vez costo/precio; NO recalcula TOTALCOSTO aquí.
        var medida = await db.MedidaModificacionAsync(s, l.Producto, l.Medida, ct);
        if (medida != null) await PrecioAsync(db, s, d.Producto, medida, d.Contexto, l.Cantidad, ct);
        l = l with { Costo = medida is null ? 0 : NumerosVb6.Formato(medida.Costo * l.TipoCambio, 5),
            ValorIdb = ImportesLineaGt.IdbModificacion(l) };
        if (!double.IsFinite(l.Costo) || !double.IsFinite(l.ValorIdb))
            throw new ReglaNegocioException("El costo o IDB excede el rango numérico permitido.");
        // Orden original: máximo descuento, costo, mínimo lista, mínimo público.
        if (l.PorcentajeDescuentoProducto > d.Producto.MaximoDescuento)
            throw new ReglaNegocioException("Falta autorización de descuento de producto superior al máximo; el SPEC no permite implementar claves.");
        if (ImportesLineaGt.ModificacionBajoCosto(l))
        {
            var empresa = await db.EmpresaAsync(s, ct);
            if (!string.IsNullOrWhiteSpace(empresa.ClaveCosto))
                throw new ReglaNegocioException("Falta autorización de precio menor al costo; el SPEC no permite implementar claves.");
            if (!solicitud.ConfirmarBajoCosto) throw new ConfirmacionCostoException("El precio total unitario es menor al costo. ¿Deseas continuar?");
        }
        if (l.TipoPrecio == "L")
        {
            if (l.Cantidad == 0) throw new ReglaNegocioException("No se puede validar el mínimo de lista con cantidad cero (división entre cero en VB6).");
            // RECUPERAR_PRECIOLISTA se ejecuta incluso si faltó la fila de PRECIOS.
            var minimo = (await PrecioAsync(db, s, d.Producto, medida ?? new MedidaAlta { Codigo = l.Medida },
                d.Contexto, l.Cantidad, ct, "L", l.Lista)).Minimo;
            if (ImportesLineaGt.ModificacionBajoMinimoLista(l, minimo))
                throw new ReglaNegocioException("Precio no válido: menor al mínimo de la lista.");
        }
        if (P(537) && l.TipoPrecio != "L")
            throw new ReglaNegocioException("PENDIENTE: mínimo público/mayorista con permiso 537 fuera del escenario entregado; requiere RecuperarDESCUENTO.");
        var escritos = false;
        try
        {
            // Tres pasos separados; ninguna transacción nueva ni cambio de esquema.
            if (await db.ActualizarImportesAsync(s, tipo, num, l, ct) == 0)
                throw new RecursoNoEncontradoException("La línea ya no existe. Actualiza el detalle.");
            escritos = true;
            if (await db.ActualizarDescripcionAsync(s, tipo, num, item, l.Descripcion, ct) == 0)
                throw new RecursoNoEncontradoException("La línea dejó de existir antes de actualizar su descripción.");
            var avisos = new List<string>();
            var recalculo = await RecalcularAsync(db, s, tipo, num, d.Estado, d.Contexto, impuesto, avisos, ct);
            return new(true, item, recalculo.Lineas, recalculo.Totales, recalculo.Descuento, avisos);
        }
        catch (Exception ex) when (escritos && ex is not OperationCanceledException)
        {
            throw new ModificacionParcialException("Los importes de la línea se guardaron, pero falló un paso posterior. Actualiza el detalle antes de continuar; no se reintentó automáticamente.", ex);
        }
    }
}
