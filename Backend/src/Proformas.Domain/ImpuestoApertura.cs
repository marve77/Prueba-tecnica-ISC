namespace Proformas.Domain;

/// <summary>Regla del umbral de BTNllenaprod para el escenario GT (permisos 243 y 247).</summary>
public static class ImpuestoApertura
{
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
