namespace Proformas.Domain;

/// <summary>Regla del umbral de BTNllenaprod para el escenario GT (permisos 243 y 247).</summary>
public static class ImpuestoApertura
{
    // Producción: BTNllenaprod_Click (6642), rama GT/243/247/suma.
    // Conserva FLOAT en las restas/sumas y DECIMAL(18,6) en el incremento.
    // Los NULL se propagan como en SQL; no se convierten en importes cero.
    public static IReadOnlyList<ImpuestoDocumentoCalculado> Recalcular(IReadOnlyList<FilaImpuestoDocumento> filas, double porcentaje)
    {
        var subtotal = filas.Where(l => l.Iva > 0).Sum(l => l.SubtotalProducto - l.DescuentoFactura) ?? 0;
        var aplica = AplicaImpuesto(subtotal);
        var resultado = new List<ImpuestoDocumentoCalculado>();
        foreach (var l in filas)
        {
            if (!aplica)
            {
                resultado.Add(new(l.Item, 0, l.Subtotal - l.DescuentoTotal + l.Iva));
                continue;
            }
            if (!(l.Iva > 0)) continue; // El UPDATE original no toca estas filas.
            var baseValor = l.SubtotalProducto - l.DescuentoFactura;
            double? impuesto = null;
            if (baseValor.HasValue)
            {
                var baseSql = decimal.Round((decimal)baseValor.Value, 6, MidpointRounding.AwayFromZero);
                var incremento = decimal.Round(baseSql * (1m + (decimal)porcentaje / 100m), 6, MidpointRounding.AwayFromZero);
                impuesto = Math.Round((double)incremento - baseValor.Value, 6, MidpointRounding.AwayFromZero);
            }
            resultado.Add(new(l.Item, impuesto, baseValor + l.Iva + impuesto));
        }
        return resultado;
    }

    public static bool AplicaImpuesto(double subtotalGravado) => subtotalGravado >= 100d;
    public static bool AplicaImpuesto(IEnumerable<LineaImpuestoApertura> lineas) =>
        lineas.Where(linea => linea.Iva > 0).Sum(linea => linea.SubtotalProducto - linea.DescuentoFactura) >= 100m;

    public static ResultadoImpuestoApertura Calcular(LineaImpuestoApertura linea, decimal porcentaje, bool aplica)
    {
        if (!aplica)
            return new ResultadoImpuestoApertura(0m, linea.Subtotal - linea.DescuentoTotal + linea.Iva);

        // En la rama de umbral alcanzado VB6 actualiza solo las líneas con IVA positivo.
        if (linea.Iva <= 0)
            return new ResultadoImpuestoApertura(linea.Impuesto, linea.Total);

        var baseImpuesto = linea.SubtotalProducto - linea.DescuentoFactura;
        var baseSql = decimal.Round(baseImpuesto, 6, MidpointRounding.AwayFromZero);
        var incremento = decimal.Round(baseSql * (1m + porcentaje / 100m), 6, MidpointRounding.AwayFromZero);
        var impuesto = decimal.Round(incremento - baseImpuesto, 6, MidpointRounding.AwayFromZero);
        return new ResultadoImpuestoApertura(impuesto, baseImpuesto + linea.Iva + impuesto);
    }
}

public sealed record LineaImpuestoApertura(decimal SubtotalProducto, decimal DescuentoFactura,
    decimal Subtotal, decimal DescuentoTotal, decimal Iva, decimal Impuesto, decimal Total);
public sealed record ResultadoImpuestoApertura(decimal Impuesto, decimal Total);
public sealed record FilaImpuestoDocumento(int Item, double? SubtotalProducto, double? DescuentoFactura,
    double? Subtotal, double? DescuentoTotal, double? Iva);
public sealed record ImpuestoDocumentoCalculado(int Item, double? Impuesto, double? Total);
