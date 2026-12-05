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
