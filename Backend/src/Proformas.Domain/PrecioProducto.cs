using System.Globalization;

namespace Proformas.Domain;

/// <summary>Ramas de precio ordinario de BUSCA_PrecioProducto (línea original 3761).</summary>
public static class PrecioProducto
{
    public static PrecioProductoResultado Resolver(PrecioProductoEntrada datos)
    {
        var tipo = datos.TipoCliente ?? datos.TipoPredeterminado;
        var lista = datos.TipoCliente is null ? datos.ListaPredeterminada : datos.ListaCliente;
        var precio = datos.Publico;
        if (tipo == "P")
        {
            if (datos.Cantidad >= datos.UmbralEscala && datos.UmbralEscala > 0)
            {
                precio = datos.Escala;
                tipo = "S";
            }
            // La condición de oferta sigue dentro de la rama pública original,
            // aunque la escala haya cambiado ya el tipo local a S.
            var fecha = datos.Fecha.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
            if (string.CompareOrdinal(fecha, datos.InicioOferta) >= 0 &&
                string.CompareOrdinal(fecha, datos.FinOferta) <= 0)
            {
                precio = datos.Oferta;
                tipo = "O";
            }
        }
        if (tipo == "E") precio = datos.Especial;
        if (tipo == "M") precio = datos.Mayorista;
        // Estas ramas tienen resolución posterior en el extracto; nunca devolver
        // el precio público aparentando que se resolvió una lista o historial.
        if (tipo is "L" or "LO" or "F" || !string.IsNullOrWhiteSpace(datos.GrupoRango))
            throw new NotSupportedException("Falta resolver lista, último precio o rango según las rutinas VB6 correspondientes.");
        var redondeado = double.Parse(precio.ToString("0.00000", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
        return new(redondeado, tipo, lista);
    }
}

public sealed record PrecioProductoEntrada(double Cantidad, DateTime Fecha, string? TipoCliente,
    string? ListaCliente, string TipoPredeterminado, string? ListaPredeterminada,
    double Publico, double Escala, double Oferta, double Especial, double Mayorista,
    double UmbralEscala, string? InicioOferta, string? FinOferta, string? GrupoRango = null);
public sealed record PrecioProductoResultado(double Precio, string TipoPrecio, string? Lista);
