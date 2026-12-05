using Proformas.Application;
using Proformas.Domain;
using Xunit;
using static Proformas.Application.Tests.AltaLineasTests;

namespace Proformas.Application.Tests;

public class CierreNumericoTests
{
    private static LineaDocumento Linea() => new() { Cantidad = 1, Equivalencia = 1, TipoCambio = 1,
        PrecioBase = 100, Precio = 100, Subtotal = 100, SubtotalProducto = 100, PorcentajeIva = 12, Costo = 50 };

    [Fact]
    public void Modificacion_real_usa_dos_decimales_de_impuesto_antes_del_recalculo()
    {
        var l = Linea() with { PrecioBase = 100.01 };
        var r = ImportesLineaGt.RecalcularModificacion(l, 2, 5, 2, true, true, true);
        Assert.Equal(12.0012, r.Iva, 6);
        Assert.Equal(5, r.Impuesto1);
        Assert.Equal(117.01, r.Total);
    }

    [Theory]
    [InlineData(true, 117)]
    [InlineData(false, 107)]
    public void Signo_del_impuesto_se_conserva_en_modificacion_y_totales(bool suma, double esperado)
    {
        var r = ImportesLineaGt.RecalcularModificacion(Linea(), 2, 5, 2, true, true, suma);
        Assert.Equal(5, r.Impuesto1);
        Assert.Equal(esperado, r.Total);
        Assert.Equal(esperado, TotalesProforma.Calcular([r], true, suma).Total);
    }

    [Fact]
    public void Cambiar_iva_conserva_descuento_producto_guardado_como_el_indice_19()
    {
        var l = Linea() with { DescuentoProducto = 9.99, PorcentajeDescuentoProducto = 10 };
        var iva = ImportesLineaGt.RecalcularModificacion(l, 19, 5, 2, true, true, true);
        var descuento = ImportesLineaGt.RecalcularModificacion(l, 7, 5, 2, true, true, true);
        Assert.Equal(9.99, iva.DescuentoProducto);
        Assert.Equal(10, descuento.DescuentoProducto);
    }

    [Fact]
    public void Precio_negativo_modificado_no_repite_las_reglas_del_alta()
    {
        var r = ImportesLineaGt.RecalcularModificacion(Linea() with { PrecioBase = -100 }, 16, 5, 2, true, true, true);
        Assert.Equal(-100, r.Subtotal);
        Assert.Equal(-12, r.Iva);
        Assert.Equal(0, r.Impuesto1); // VB6 exige IVA > 0.
        Assert.Equal(-112, r.Total);
        Assert.Equal(50, r.Costo); // No invierte costo como AGREGAproducto.
    }

    [Theory]
    [InlineData(1, 1.13)]
    [InlineData(-1, -1.13)]
    public void Idb_conserva_ROUND_de_SQL_en_empates_positivos_y_negativos(double cantidad, double esperado)
    {
        var l = Linea() with { Cantidad = cantidad, PrecioIdb = 1.125, PorcentajeIdb = 100 };
        Assert.Equal(esperado, ImportesLineaGt.IdbModificacion(l));
    }

    [Theory]
    [InlineData(1.125, 1.13)]
    [InlineData(-1.125, -1.13)]
    public void Formato_NET_caracteriza_empates_sin_afirmar_equivalencia_VB6(double valor, double esperado)
    {
        // Contrato observable de la adaptación actual. Falta contrastar Format de VB6.
        Assert.Equal(esperado, NumerosVb6.Formato(valor, 2));
    }

    [Fact]
    public async Task Cantidad_historica_cero_en_lista_se_rechaza_antes_de_dividir()
    {
        var db = new Datos { Filas = [Linea() with { Item = 1, Producto = "PROD01", Medida = "UND", TipoPrecio = "L", Cantidad = 0 }] };
        var e = await Assert.ThrowsAsync<ReglaNegocioException>(() => Servicio(db).ModificarAsync(AltaLineasTests.Sesion, "COT", "1", 1, new([]), default));
        Assert.Contains("cantidad cero", e.Message);
        Assert.Empty(db.Escrituras);
    }

    [Fact]
    public void Totales_vacios_no_dividen_entre_cero()
    {
        var r = TotalesProforma.Calcular([], true, true);
        Assert.Equal(0, r.Total);
        Assert.Equal(0, r.PorcentajeDescuentoProducto);
        Assert.Equal(0, r.PorcentajeDescuentoTotal);
    }

    [Fact]
    public void Descuento_automatico_resta_542_y_topa_543_sin_alterar_porcentaje_producto()
    {
        var l = Linea() with { DescuentoProducto = 10, PorcentajeDescuentoProducto = 10,
            SubtotalProducto = 90, MaximoDescuento = 20 };
        var r = TotalesProforma.AplicarDescuento(l, 40, 5, true, true, true, true, true);
        Assert.Equal(10, r.PorcentajeDescuentoProducto);
        Assert.Equal(10, r.PorcentajeDescuentoDocumento);
        Assert.Equal(19, r.DescuentoTotal);
        Assert.Equal(94.77, r.Total);
    }

    [Theory]
    [InlineData(99.99, 0, 111.99)]
    [InlineData(100, 5, 117)]
    [InlineData(100.01, 5.0005, 117.0117)]
    public void Motor_de_apertura_produccion_respeta_umbral_y_precision(double baseValor, double impuesto, double total)
    {
        // IVA del caso 100.01 ya calculado a seis decimales por VB6.
        var iva = baseValor == 100.01 ? 12.0012 : 12;
        var r = Assert.Single(ImpuestoApertura.Recalcular([new(1, baseValor, 0, baseValor, 0, iva)], 5));
        Assert.Equal(impuesto, r.Impuesto!.Value, 6);
        Assert.Equal(total, r.Total!.Value, 6);
    }

    [Fact]
    public void Apertura_no_modifica_exentos_al_alcanzar_umbral_y_no_usa_su_base()
    {
        var r = ImpuestoApertura.Recalcular([new(1, 100, 0, 100, 0, 12), new(2, 500, 0, 500, 0, 0)], 5);
        Assert.Equal(1, Assert.Single(r).Item);
        var bajo = ImpuestoApertura.Recalcular([new(1, 99, 0, 99, 0, 12), new(2, 500, 0, 500, 0, 0)], 5);
        Assert.All(bajo, l => Assert.Equal(0, l.Impuesto));
    }

    [Fact]
    public void Apertura_propaga_null_de_SQL_sin_inventar_ceros()
    {
        var bajo = Assert.Single(ImpuestoApertura.Recalcular([new(1, null, 0, null, 0, 12)], 5));
        Assert.Equal(0, bajo.Impuesto);
        Assert.Null(bajo.Total);
        var alto = ImpuestoApertura.Recalcular([new(1, 100, 0, 100, 0, 12), new(2, null, 0, 100, 0, 12)], 5);
        Assert.Null(alto[1].Impuesto);
        Assert.Null(alto[1].Total);
    }
}
