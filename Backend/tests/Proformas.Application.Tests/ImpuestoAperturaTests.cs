using Proformas.Domain;
using Xunit;

namespace Proformas.Application.Tests;

public class ImpuestoAperturaTests
{
    [Theory]
    [InlineData("99.99", false)]
    [InlineData("100.00", true)]
    public void Umbral_considera_solo_base_de_lineas_con_iva(string subtotal, bool esperado)
    {
        var lineas = new[] { new LineaImpuestoApertura(decimal.Parse(subtotal, System.Globalization.CultureInfo.InvariantCulture), 0, 0, 0, 12, 0, 0), new LineaImpuestoApertura(500, 0, 0, 0, 0, 0, 0) };
        Assert.Equal(esperado, ImpuestoApertura.AplicaImpuesto(lineas));
    }

    [Fact]
    public void Con_umbral_calcula_impuesto_y_total_para_linea_gravada()
    {
        var linea = new LineaImpuestoApertura(100.01m, 0, 100.01m, 0, 12.0012m, 0, 0);
        var resultado = ImpuestoApertura.Calcular(linea, 5m, true);
        Assert.Equal(5.000500m, resultado.Impuesto);
        Assert.Equal(117.011700m, resultado.Total);
    }

    [Fact]
    public void Sin_umbral_elimina_impuesto_y_recalcula_total()
    {
        var linea = new LineaImpuestoApertura(90, 0, 100, 10, 10.8m, 4.5m, 105.3m);
        var resultado = ImpuestoApertura.Calcular(linea, 5, false);
        Assert.Equal(0m, resultado.Impuesto);
        Assert.Equal(100.8m, resultado.Total);
    }

    [Fact]
    public void Con_umbral_conserva_linea_sin_iva()
    {
        var linea = new LineaImpuestoApertura(50, 0, 50, 0, 0, 3, 53);
        var resultado = ImpuestoApertura.Calcular(linea, 5, true);
        Assert.Equal(3m, resultado.Impuesto);
        Assert.Equal(53m, resultado.Total);
    }
}
