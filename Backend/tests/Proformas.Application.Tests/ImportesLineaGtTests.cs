using Proformas.Domain;
using Xunit;

namespace Proformas.Application.Tests;

public class ImportesLineaGtTests
{
    [Fact]
    public void Alta_y_modificacion_conservan_distinta_precision_de_impuesto()
    {
        var datos = new ImportesLineaEntrada(1, 1, 100.01, 50, 0, 0, 20, 12, 5);
        var alta = ImportesLineaGt.Alta(datos);
        var modificacion = ImportesLineaGt.Modificacion(datos);
        Assert.Equal(12.0012, alta.Iva, 6);
        Assert.Equal(5.0005, alta.Impuesto1, 6);
        Assert.Equal(5, modificacion.Impuesto1);
        Assert.Equal(117.01, alta.Total, 2);
        Assert.Equal(117.01, modificacion.Total, 2);
    }

    [Fact]
    public void Permiso_542_reduce_descuento_producto_si_documento_es_menor()
    {
        var datos = new ImportesLineaEntrada(1, 1, 100, 50, 10, 0, 20, 12, 5);
        var alta = ImportesLineaGt.Alta(datos);
        var modificacion = ImportesLineaGt.Modificacion(datos);
        Assert.Equal(0, alta.PorcentajeDescuentoProducto);
        Assert.Equal(0, alta.DescuentoTotal);
        Assert.Equal(10, modificacion.DescuentoTotal);
    }

    [Fact]
    public void Alta_tope_543_limita_el_descuento_restante()
    {
        var resultado = ImportesLineaGt.Alta(new(1, 12, 100, 50, 10, 30, 20, 12, 5));
        Assert.Equal(12, resultado.CantidadInventario);
        Assert.Equal(10, resultado.PorcentajeDescuentoProducto);
        Assert.Equal(10, resultado.PorcentajeDescuentoDocumento);
        Assert.Equal(19, resultado.DescuentoTotal);
        Assert.Equal(81, resultado.BaseImpuestos);
    }

    [Fact]
    public void Producto_sin_iva_no_calcula_impuesto1()
    {
        var resultado = ImportesLineaGt.Alta(new(1, 1, 60, 30, 0, 0, 10, 0, 5));
        Assert.Equal(0, resultado.Iva);
        Assert.Equal(0, resultado.Impuesto1);
        Assert.Equal(60, resultado.Total);
    }

    [Fact]
    public void Precio_negativo_en_alta_elimina_descuentos_y_cambia_signo_costo()
    {
        var resultado = ImportesLineaGt.Alta(new(1, 1, -100, 50, 10, 20, 20, 12, 5));
        Assert.Equal(0, resultado.DescuentoTotal);
        Assert.Equal(-50, resultado.TotalCosto);
        Assert.Equal(-112, resultado.Total);
    }

    [Fact]
    public void Cantidad_cero_produce_importes_cero_sin_division()
    {
        var resultado = ImportesLineaGt.Alta(new(0, 12, 100, 50, 0, 0, 20, 12, 5));
        Assert.Equal(0, resultado.Total);
        Assert.Equal(0, resultado.CantidadInventario);
    }
}
