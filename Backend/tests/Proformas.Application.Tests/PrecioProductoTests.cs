using Proformas.Domain;
using Xunit;

namespace Proformas.Application.Tests;

public class PrecioProductoTests
{
    private static PrecioProductoEntrada Datos => new(1, new DateTime(2026, 12, 4), "P", "", "P", "", 100, 90, 80, 75, 70, 10, "20261201", "20261231");

    [Fact]
    public void Oferta_tiene_prioridad_sobre_escala_en_cliente_publico()
    {
        var resultado = PrecioProducto.Resolver(Datos with { Cantidad = 10 });
        Assert.Equal(80, resultado.Precio);
        Assert.Equal("O", resultado.TipoPrecio);
    }

    [Fact]
    public void Escala_aplica_en_el_limite_si_no_hay_oferta_vigente()
    {
        var resultado = PrecioProducto.Resolver(Datos with { Cantidad = 10, Fecha = new DateTime(2027, 1, 1) });
        Assert.Equal(90, resultado.Precio);
        Assert.Equal("S", resultado.TipoPrecio);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(31)]
    public void Oferta_incluye_ambos_extremos_de_fecha(int dia)
    {
        Assert.Equal(80, PrecioProducto.Resolver(Datos with { Fecha = new DateTime(2026, 12, dia) }).Precio);
    }

    [Theory]
    [InlineData("M", 70)]
    [InlineData("E", 75)]
    public void Precio_de_cliente_no_se_sustituye_por_oferta_publica(string tipo, double esperado)
    {
        Assert.Equal(esperado, PrecioProducto.Resolver(Datos with { TipoCliente = tipo }).Precio);
    }

    [Fact]
    public void Cliente_no_recuperado_usa_tipo_y_lista_del_escenario()
    {
        var resultado = PrecioProducto.Resolver(Datos with { TipoCliente = null, TipoPredeterminado = "M", ListaPredeterminada = "DEF" });
        Assert.Equal(70, resultado.Precio);
        Assert.Equal("DEF", resultado.Lista);
    }

    [Theory]
    [InlineData("L")]
    [InlineData("LO")]
    [InlineData("F")]
    public void Rama_no_migrada_no_devuelve_precio_publico(string tipo)
    {
        Assert.Throws<NotSupportedException>(() => PrecioProducto.Resolver(Datos with { TipoCliente = tipo }));
    }
}
