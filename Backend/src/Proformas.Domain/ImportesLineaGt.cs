using System.Globalization;

namespace Proformas.Domain;

// Núcleo de importes GT, permisos 243/247/542/543 del escenario.
// Precio de venta y costo deben llegar resueltos por las reglas de producto/medida/cambio.
// No incluye autorizaciones, persistencia ni el recálculo posterior de BTNllenaprod.
public static class ImportesLineaGt
{
    // Adaptación provisional de Format -> conversión numérica. Los empates de
    // redondeo deben caracterizarse contra VB6 antes de declarar paridad completa.
    private static double Formato(double valor, int decimales) => double.Parse(
        valor.ToString("0." + new string('0', decimales), CultureInfo.InvariantCulture),
        CultureInfo.InvariantCulture);

    public static ImportesLineaResultado Alta(ImportesLineaEntrada datos, bool permiso542 = true, bool permiso543 = true,
        bool ivaPorProducto = true, bool impuestoPorProducto = true, bool sumaImpuesto = true)
    {
        var producto = datos.DescuentoProducto;
        var documento = datos.DescuentoDocumento;
        var costo = datos.CostoUnitario;
        if (datos.PrecioVenta < 0)
        {
            producto = documento = 0;
            if (costo > 0) costo = -costo;
        }
        if (datos.TipoPrecio == "O" || datos.TipoProducto == "B")
            producto = documento = 0;

        // AGREGAproducto (2831): permiso 542, seguido de los topes del 543.
        var diferencia = documento - producto;
        if (permiso542) {
            if (diferencia >= 0) documento = diferencia;
            else { producto = documento; documento = 0; }
        }
        var restante = datos.MaximoDescuento - producto;
        if (permiso543) {
            if (restante < 0) { producto = datos.MaximoDescuento; restante = 0; }
            if (restante - documento < 0) documento = restante;
        }
        return Calcular(datos, producto, documento, costo, 6, ivaPorProducto, impuestoPorProducto, sumaImpuesto);
    }

    // Numabcdatos_LostFocus (9747): rama de cambio de cantidad/precio/% de descuento.
    // No aplica de nuevo el ajuste 542/543 del alta. Las validaciones de ejecución
    // de BTNabcejecutar_Click se realizan fuera de este núcleo.
    public static ImportesLineaResultado Modificacion(ImportesLineaEntrada datos) =>
        Calcular(datos, datos.DescuentoProducto, datos.DescuentoDocumento, datos.CostoUnitario, 2);

    // Numabcdatos_LostFocus (9747), índices editables 2/7/16/17/19.
    // La aplicación ya asignó el control cambiado y resolvió precio/costo si fue cantidad.
    // Conserva el subtotal y totalcosto anteriores cuando el evento no los recalcula.
    public static LineaDocumento RecalcularModificacion(LineaDocumento linea, int campo, double impuesto,
        int decimalesPrecio, bool ivaPorProducto, bool impuestoPorProducto, bool sumaImpuesto)
    {
        if (campo is 2 or 16 or 17)
        {
            var venta = NumerosVb6.Formato(linea.PrecioBase * linea.TipoCambio, decimalesPrecio);
            linea = linea with {
                Precio = venta,
                CantidadInventario = Formato(linea.Cantidad * linea.Equivalencia, 2),
                Subtotal = Formato(linea.Cantidad * venta, 2),
                TotalCosto = Formato(linea.Cantidad * linea.Costo, 2)
            };
        }
        // El índice 19 cambia el IVA, sin recalcular el descuento de producto.
        var dp = campo == 19 ? linea.DescuentoProducto : Formato(linea.Subtotal * linea.PorcentajeDescuentoProducto / 100, 2);
        var sp = Formato(linea.Subtotal - dp, 2);
        var dd = Formato(sp * linea.PorcentajeDescuentoDocumento / 100, 2);
        var dt = Formato(dp + dd, 2);
        var baseValor = Formato(linea.Subtotal - dt, 2);
        var iva = ivaPorProducto ? Formato(Formato(baseValor * (1 + linea.PorcentajeIva / 100), 6) - baseValor, 6) : 0;
        var i = impuestoPorProducto && iva > 0 ? Formato(Formato(baseValor * (1 + impuesto / 100), 2) - baseValor, 2) : 0;
        return linea with { DescuentoProducto = dp, SubtotalProducto = sp, DescuentoDocumento = dd,
            DescuentoTotal = dt, Iva = iva, Impuesto1 = i,
            Total = Formato(baseValor + iva + (sumaImpuesto ? i : -i), 2) };
    }

    // BTNabcejecutar_Click (5583): no reutilizar el mínimo del alta.
    public static bool ModificacionBajoCosto(LineaDocumento linea) => linea.Cantidad != 0 &&
        Formato(linea.Total / linea.Cantidad, 2) < linea.Costo;

    public static bool ModificacionBajoMinimoLista(LineaDocumento linea, double minimo) =>
        Formato((linea.Total - linea.Iva + linea.Impuesto1) / linea.Cantidad, 2) < Formato(minimo, 2);

    // ROUND del UPDATE original: la fórmula permanece en dominio, no en Dapper.
    public static double IdbModificacion(LineaDocumento linea) => Math.Round(
        linea.Cantidad * linea.PrecioIdb * linea.PorcentajeIdb / 100, 2, MidpointRounding.AwayFromZero);

    private static ImportesLineaResultado Calcular(ImportesLineaEntrada datos, double porProducto,
        double porDocumento, double costo, int decimalesImpuesto, bool ivaPorProducto = true,
        bool impuestoPorProducto = true, bool sumaImpuesto = true)
    {
        var cantidadInventario = Formato(datos.Cantidad * datos.Equivalencia, 2);
        var subtotal = Formato(datos.Cantidad * datos.PrecioVenta, 2);
        var descuentoProducto = Formato(subtotal * porProducto / 100, 2);
        var subtotalProducto = Formato(subtotal - descuentoProducto, 2);
        var descuentoDocumento = Formato(subtotalProducto * porDocumento / 100, 2);
        var descuentoTotal = Formato(descuentoProducto + descuentoDocumento, 2);
        var baseImpuestos = Formato(subtotal - descuentoTotal, 2);
        var iva = ivaPorProducto ? Formato(Formato(baseImpuestos * (1 + datos.PorcentajeIva / 100), 6) - baseImpuestos, 6) : 0;
        var impuesto = impuestoPorProducto && iva > 0
            ? Formato(Formato(baseImpuestos * (1 + datos.PorcentajeImpuesto1 / 100), decimalesImpuesto) - baseImpuestos, decimalesImpuesto)
            : 0;
        var total = Formato(baseImpuestos + iva + (sumaImpuesto ? impuesto : -impuesto), 2);
        var totalCosto = Formato(datos.Cantidad * costo, 2);
        return new(cantidadInventario, porProducto, porDocumento, subtotal, descuentoProducto,
            subtotalProducto, descuentoDocumento, descuentoTotal, baseImpuestos, iva, impuesto,
            total, costo, totalCosto);
    }
}

public sealed record ImportesLineaEntrada(double Cantidad, double Equivalencia, double PrecioVenta,
    double CostoUnitario, double DescuentoProducto, double DescuentoDocumento,
    double MaximoDescuento, double PorcentajeIva, double PorcentajeImpuesto1,
    string TipoPrecio = "P", string TipoProducto = "P");

public sealed record ImportesLineaResultado(double CantidadInventario, double PorcentajeDescuentoProducto,
    double PorcentajeDescuentoDocumento, double Subtotal, double DescuentoProducto,
    double SubtotalProducto, double DescuentoDocumento, double DescuentoTotal,
    double BaseImpuestos, double Iva, double Impuesto1, double Total, double CostoUnitario, double TotalCosto);
