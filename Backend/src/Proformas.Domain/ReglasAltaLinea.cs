namespace Proformas.Domain;

public static class ReglasAltaLinea
{
    public static double FactorCambio(bool productoEnDolares, bool documentoEnDolares, double cambio)
    {
        if (productoEnDolares) return documentoEnDolares ? 1 : cambio;
        if (!documentoEnDolares) return 1;
        if (cambio == 0) throw new InvalidOperationException("No se puede convertir a dólares con tipo de cambio cero (AGREGAproducto).");
        return 1 / cambio;
    }

    // Después de consumir el máximo con 543, VB6 lo vuelve a utilizar para validar.
    public static bool RequiereClaveDescuento(double originalMaximo, ImportesLineaResultado importes, bool permiso543)
    {
        var comparacion = permiso543
            ? Math.Max(0, originalMaximo - importes.PorcentajeDescuentoProducto - importes.PorcentajeDescuentoDocumento)
            : originalMaximo;
        return importes.PorcentajeDescuentoProducto > comparacion;
    }

    // CALCULOdePUNTOS (16675). Factor IVA histórico viene del parámetro de la empresa.
    public static double Puntos(string tipoProducto, string tipo, double factor, double cantidad,
        double precio, double total, double factorIva)
    {
        if (tipoProducto == "L") return cantidad;
        return tipo switch
        {
            "01" => factor * cantidad,
            "02" => factor == 0 ? 0 : NumerosVb6.Formato(precio / factor * cantidad, 2),
            "03" => factor == 0 ? 0 : NumerosVb6.Formato(precio / factorIva / factor * cantidad, 2),
            "04" => NumerosVb6.Formato(precio * factor * cantidad, 2),
            "05" => NumerosVb6.Formato(precio / factorIva * factor * cantidad, 2),
            "06" => NumerosVb6.Formato(total * factor / 100, 2),
            _ => 0
        };
    }
}
