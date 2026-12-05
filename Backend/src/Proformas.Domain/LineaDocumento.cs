using System.Globalization;

namespace Proformas.Domain;

// Nombres descriptivos para las columnas asignadas por AGREGAproducto (2831).
public sealed record LineaDocumento
{
    public int Item { get; init; }
    public string Producto { get; init; } = "";
    public string Descripcion { get; init; } = "";
    public string Medida { get; init; } = "";
    public string Bodega { get; init; } = "";
    public string TipoProducto { get; init; } = "";
    public string TipoPrecio { get; init; } = "P";
    public string Lista { get; init; } = "";
    public double Cantidad { get; init; }
    public double Equivalencia { get; init; }
    public double CantidadInventario { get; init; }
    public double Precio { get; init; }
    public double PrecioBase { get; init; }
    public double PrecioOriginal { get; init; }
    public double PrecioMinimo { get; init; }
    public double TipoCambio { get; init; }
    public double Subtotal { get; init; }
    public double PorcentajeDescuentoProducto { get; init; }
    public double DescuentoProducto { get; init; }
    public double SubtotalProducto { get; init; }
    public double PorcentajeDescuentoDocumento { get; init; }
    public double DescuentoDocumento { get; init; }
    public double DescuentoTotal { get; init; }
    public double PorcentajeIva { get; init; }
    public double Iva { get; init; }
    public double Impuesto1 { get; init; }
    public double Total { get; init; }
    public double Costo { get; init; }
    public double TotalCosto { get; init; }
    public double CostoInventario { get; init; }
    public double TotalCostoInventario { get; init; }
    public double CostoInventarioDolares { get; init; }
    public double TotalCostoInventarioDolares { get; init; }
    public double CostoBodega { get; init; }
    public double TotalCostoBodega { get; init; }
    public double PrecioFin { get; init; }
    public double TotalPrecioFin { get; init; }
    public double Flete { get; init; }
    public double Puntos { get; init; }
    public double PrecioIdb { get; init; }
    public double PorcentajeIdb { get; init; }
    public double ValorIdb { get; init; }
    public double ImpuestoCombustible { get; init; }
    public double PorcentajeTimbre { get; init; }
    public double Timbre { get; init; }
    public double MaximoDescuento { get; init; }
    public bool Exento { get; init; }
}

public static class NumerosVb6
{
    // Format -> texto -> Double. No se afirma equivalencia en todos los empates binarios.
    public static double Formato(double valor, int decimales) => double.Parse(
        valor.ToString(decimales == 0 ? "0" : "0." + new string('0', decimales), CultureInfo.InvariantCulture),
        CultureInfo.InvariantCulture);
}

public sealed record TotalesDocumento(double Subtotal, double DescuentoProducto, double SubtotalProducto,
    double DescuentoDocumento, double DescuentoTotal, double PorcentajeDescuentoProducto,
    double PorcentajeDescuentoTotal, double Iva, double Impuesto1, double Exento, double Timbre,
    double Idb, double Costo, double Total);

public static class TotalesProforma
{
    // BTNllenaprod_Click (6642): suma por ítem descendente, después redondea impuestos agregados.
    public static TotalesDocumento Calcular(IEnumerable<LineaDocumento> filas, bool ivaPorProducto, bool sumaImpuesto)
    {
        double subtotal = 0, dp = 0, dd = 0, dt = 0, iva = 0, impuesto = 0, exento = 0, timbre = 0, idb = 0, costo = 0;
        foreach (var l in filas.OrderByDescending(l => l.Item))
        {
            subtotal += l.Subtotal; dp += l.DescuentoProducto; dd += l.DescuentoDocumento; dt += l.DescuentoTotal;
            iva += l.Iva; impuesto += l.Impuesto1; timbre += l.Timbre; idb += l.ValorIdb; costo += l.TotalCosto;
            if (ivaPorProducto && l.Iva == 0) exento += l.Total - l.Impuesto1;
            if (!ivaPorProducto && l.Exento) exento += l.Total;
        }
        iva = NumerosVb6.Formato(iva, 2); impuesto = NumerosVb6.Formato(impuesto, 2);
        return new(subtotal, dp, NumerosVb6.Formato(subtotal - dp, 2), dd, dt,
            subtotal == 0 ? 0 : NumerosVb6.Formato(dp * 100 / subtotal, 2),
            subtotal == 0 ? 0 : NumerosVb6.Formato(dt * 100 / subtotal, 6), iva, impuesto,
            exento, timbre, idb, costo, NumerosVb6.Formato(subtotal - dt + iva + (sumaImpuesto ? impuesto : -impuesto) + timbre, 2));
    }

    // Recálculo previo al descuento automático. Replica la condición y los 6 decimales del SQL.
    public static LineaDocumento RecalcularImpuesto(LineaDocumento l, bool aplica, double porcentaje, bool suma)
    {
        if (!aplica) return l with { Impuesto1 = 0, Total = l.Subtotal - l.DescuentoTotal + l.Iva };
        if (l.Iva <= 0) return l;
        var baseValor = l.SubtotalProducto - l.DescuentoDocumento;
        // CAST DECIMAL(18,6), factor decimal y ROUND de SQL Server (empates alejados de cero).
        var factor = 1m + (decimal)porcentaje / 100m;
        var baseSql = decimal.Round((decimal)baseValor, 6, MidpointRounding.AwayFromZero);
        var impuesto = (double)decimal.Round(decimal.Round(baseSql * factor, 6, MidpointRounding.AwayFromZero) - (decimal)baseValor, 6, MidpointRounding.AwayFromZero);
        return l with { Impuesto1 = impuesto, Total = baseValor + l.Iva + (suma ? impuesto : -impuesto) };
    }

    // ACTUALIZAdescuentoproductos (11454), distinto de los ajustes iniciales del alta.
    public static LineaDocumento AplicarDescuento(LineaDocumento l, double porcentaje, double impuesto,
        bool permiso542, bool permiso543, bool ivaPorProducto, bool impuestoPorProducto, bool suma)
    {
        var p = permiso542 ? Math.Max(0, porcentaje - l.PorcentajeDescuentoProducto) : porcentaje;
        if (permiso543) p = Math.Min(p, Math.Max(0, l.MaximoDescuento - l.PorcentajeDescuentoProducto));
        var dd = NumerosVb6.Formato(l.SubtotalProducto * p / 100, 2);
        var totalDescuento = NumerosVb6.Formato(l.DescuentoProducto + dd, 2);
        var b = NumerosVb6.Formato(l.Subtotal - totalDescuento, 2);
        var iva = ivaPorProducto ? NumerosVb6.Formato(NumerosVb6.Formato(b * (1 + l.PorcentajeIva / 100), 6) - b, 6) : 0;
        var i = impuestoPorProducto && iva > 0 ? NumerosVb6.Formato(NumerosVb6.Formato(b * (1 + impuesto / 100), 2) - b, 2) : 0;
        return l with { PorcentajeDescuentoDocumento = p, DescuentoDocumento = dd, DescuentoTotal = totalDescuento,
            Iva = iva, Impuesto1 = i, Total = NumerosVb6.Formato(b + iva + (suma ? i : -i), 2) };
    }
}
