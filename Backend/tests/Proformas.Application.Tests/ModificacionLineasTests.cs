using Proformas.Application;
using Proformas.Domain;
using Xunit;
using static Proformas.Application.Tests.AltaLineasTests;

namespace Proformas.Application.Tests;

// BtnModificar_Click 6953 → Numabcdatos_LostFocus 9747 → BTNabcejecutar_Click 5583.
public class ModificacionLineasTests
{
    private static LineaDocumento Linea() => new() {
        Item = 1, Producto = "PROD01", Medida = "UND", Descripcion = "Original", TipoPrecio = "P",
        Cantidad = 1, Equivalencia = 1, CantidadInventario = 1, Precio = 100, PrecioBase = 100, TipoCambio = 1,
        Subtotal = 100, SubtotalProducto = 100, PorcentajeIva = 12, Iva = 12, Impuesto1 = 5, Total = 117,
        Costo = 50, TotalCosto = 50, Puntos = 2, TotalCostoInventario = 50, TotalPrecioFin = 100
    };
    private static Datos DatosConLinea(LineaDocumento? l = null) => new() { Filas = [l ?? Linea()] };
    private static ModificarLineaSolicitud Cantidad(double valor) => new([new(2, valor)]);

    [Fact]
    public async Task Preparar_carga_linea_y_bloquea_descuento_542_543_sin_escribir()
    {
        var db = DatosConLinea(Linea() with { TipoPrecio = "LO", Lista = "L1" });
        var vista = await Servicio(db).PrepararModificacionAsync(AltaLineasTests.Sesion, "COT", "1", 1, new(), default);
        Assert.Equal("L", vista.Linea.TipoPrecio);
        Assert.Equal("L1", vista.Linea.Lista);
        Assert.False(vista.Permisos.Precio);
        Assert.False(vista.Permisos.Descuento);
        Assert.False(vista.Permisos.Cambio);
        Assert.True(vista.Permisos.Descripcion);
        Assert.True(vista.Permisos.Iva);
        Assert.Empty(db.Escrituras);
    }

    [Fact]
    public async Task Vista_previa_cantidad_reconsulta_precio_pero_no_guarda()
    {
        var db = DatosConLinea();
        db.Medida.Publico = 120;
        var vista = await Servicio(db).CalcularModificacionAsync(AltaLineasTests.Sesion, "COT", "1", 1, Cantidad(2), default);
        Assert.Equal(240, vista.Linea.Subtotal);
        Assert.Equal(28.8, vista.Linea.Iva, 6);
        Assert.Equal(12, vista.Linea.Impuesto1);
        Assert.Equal(280.8, vista.Linea.Total, 2);
        Assert.Equal(1, db.Filas[0].Cantidad);
        Assert.Empty(db.Escrituras);
    }

    [Fact]
    public async Task Guardar_confirma_importes_descripcion_y_recalculo_en_orden()
    {
        var db = DatosConLinea();
        var r = await Servicio(db).ModificarAsync(AltaLineasTests.Sesion, "COT", "1", 1,
            Cantidad(2) with { Descripcion = "Descripción 'parametrizada'" }, default);
        Assert.Equal(new[] { "modificar", "descripcion", "impuestos", "primera" }, db.Escrituras);
        Assert.True(r.Actualizada);
        Assert.Equal(234, r.Totales.Total);
        Assert.Equal("Descripción 'parametrizada'", r.Lineas[0].Descripcion);
        Assert.Equal("PROD01", r.Lineas[0].Producto);
        Assert.Equal("UND", r.Lineas[0].Medida);
        Assert.Equal(2, r.Lineas[0].Puntos); // Omisiones del UPDATE original conservadas.
        Assert.Equal(50, r.Lineas[0].TotalCostoInventario);
        Assert.Equal(100, r.Lineas[0].TotalPrecioFin);
    }

    [Theory]
    [InlineData("A")]
    [InlineData("I")]
    [InlineData("F")]
    [InlineData("T")]
    public async Task Documento_no_editable_no_escribe(string estado)
    {
        var db = DatosConLinea(); db.Estado.Cabecera.Estatus = estado;
        await Assert.ThrowsAsync<DocumentoSoloLecturaException>(() => Servicio(db).ModificarAsync(AltaLineasTests.Sesion, "COT", "1", 1, Cantidad(2), default));
        Assert.Empty(db.Escrituras);
    }

    [Fact]
    public async Task Item_inexistente_no_escribe()
    {
        var db = DatosConLinea();
        await Assert.ThrowsAsync<RecursoNoEncontradoException>(() => Servicio(db).ModificarAsync(AltaLineasTests.Sesion, "COT", "1", 9, Cantidad(2), default));
        Assert.Empty(db.Escrituras);
    }

    [Theory]
    [InlineData(2, 0)]
    [InlineData(2, -1)]
    [InlineData(16, 150)]
    [InlineData(17, 7.8)]
    [InlineData(7, 5)]
    [InlineData(99, 1)]
    public async Task Entradas_invalidas_o_sin_permiso_no_escriben(int campo, double valor)
    {
        var db = DatosConLinea();
        await Assert.ThrowsAsync<ReglaNegocioException>(() => Servicio(db).ModificarAsync(AltaLineasTests.Sesion, "COT", "1", 1, new([new(campo, valor)]), default));
        Assert.Empty(db.Escrituras);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public async Task Numero_no_finito_se_rechaza(double valor)
    {
        var db = DatosConLinea();
        await Assert.ThrowsAsync<ReglaNegocioException>(() => Servicio(db).CalcularModificacionAsync(AltaLineasTests.Sesion, "COT", "1", 1, Cantidad(valor), default));
        Assert.Empty(db.Escrituras);
    }

    [Fact]
    public async Task Descuento_superior_al_maximo_pide_autorizacion_antes_de_escribir()
    {
        var db = DatosConLinea(Linea() with { PorcentajeDescuentoProducto = 21 });
        var e = await Assert.ThrowsAsync<ReglaNegocioException>(() => Servicio(db).ModificarAsync(AltaLineasTests.Sesion, "COT", "1", 1, new([]), default));
        Assert.Contains("autorización de descuento", e.Message);
        Assert.Empty(db.Escrituras);
    }

    [Fact]
    public async Task Bajo_costo_exige_confirmacion_y_clave_no_se_sustituye_por_confirmacion()
    {
        var db = DatosConLinea(); db.Medida.Costo = 200;
        await Assert.ThrowsAsync<ConfirmacionCostoException>(() => Servicio(db).ModificarAsync(AltaLineasTests.Sesion, "COT", "1", 1, Cantidad(2), default));
        Assert.Empty(db.Escrituras);
        db.Empresa = db.Empresa with { ClaveCosto = "USUARIO" };
        await Assert.ThrowsAsync<ReglaNegocioException>(() => Servicio(db).ModificarAsync(AltaLineasTests.Sesion, "COT", "1", 1,
            Cantidad(2) with { ConfirmarBajoCosto = true }, default));
        Assert.Empty(db.Escrituras);
        db.Empresa = db.Empresa with { ClaveCosto = "" };
        var r = await Servicio(db).ModificarAsync(AltaLineasTests.Sesion, "COT", "1", 1, Cantidad(2) with { ConfirmarBajoCosto = true }, default);
        Assert.True(r.Actualizada);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Fallo_posterior_conserva_importes_y_se_comunica_como_parcial(bool descripcion)
    {
        var db = DatosConLinea(); db.FallaDescripcion = descripcion; db.FallaRecalculo = !descripcion;
        await Assert.ThrowsAsync<ModificacionParcialException>(() => Servicio(db).ModificarAsync(AltaLineasTests.Sesion, "COT", "1", 1,
            Cantidad(2) with { Descripcion = "Nueva" }, default));
        Assert.Equal(2, db.Filas[0].Cantidad);
        Assert.Equal(descripcion ? "Original" : "Nueva", db.Filas[0].Descripcion);
    }

    [Fact]
    public async Task Catalogo_de_costo_actualizado_no_corrige_totalcosto_del_panel()
    {
        var db = DatosConLinea(); db.Medida.Costo = 60;
        await Servicio(db).ModificarAsync(AltaLineasTests.Sesion, "COT", "1", 1, new([], "Nueva"), default);
        Assert.Equal(60, db.Modificada!.Costo);
        Assert.Equal(50, db.Modificada.TotalCosto); // Hallazgo replicado: no recalcula aquí.
    }

    [Fact]
    public async Task Minimo_de_lista_conserva_suma_del_impuesto_y_no_convierte_el_minimo()
    {
        var db = DatosConLinea(Linea() with { TipoPrecio = "L", Lista = "L1", TipoCambio = 7.8 });
        db.Medida.Costo = 0; // Aislar el mínimo de lista de la autorización por costo.
        db.ListaPrecios = [new(1, 1, 100, 0, 0, 100, 105, 0, "", "")];
        // BTNabcejecutar compara (117-12+5)/1=110 con 105. No compara con 105*7.8.
        await Servicio(db).ModificarAsync(AltaLineasTests.Sesion, "COT", "1", 1, new([]), default);
        Assert.Contains("modificar", db.Escrituras);
    }

    [Fact]
    public async Task Datos_antiguos_con_factor_cero_no_se_reparan_silenciosamente()
    {
        var db = DatosConLinea(Linea() with { TipoCambio = 0, PrecioBase = 0, Equivalencia = 0, PorcentajeIva = 0 });
        var vista = await Servicio(db).CalcularModificacionAsync(AltaLineasTests.Sesion, "COT", "1", 1, Cantidad(2), default);
        Assert.Equal(100, vista.Linea.PrecioBase);
        Assert.Equal(0, vista.Linea.TipoCambio);
        Assert.Equal(0, vista.Linea.Total);
        Assert.Empty(db.Escrituras);
    }

    [Fact]
    public async Task Orden_de_eventos_precio_y_cantidad_se_conserva()
    {
        var db = DatosConLinea(); var svc = Servicio(db, 5);
        var primeroPrecio = await svc.CalcularModificacionAsync(AltaLineasTests.Sesion, "COT", "1", 1, new([new(16, 150), new(2, 2)]), default);
        var primeroCantidad = await svc.CalcularModificacionAsync(AltaLineasTests.Sesion, "COT", "1", 1, new([new(2, 2), new(16, 150)]), default);
        Assert.Equal(200, primeroPrecio.Linea.Subtotal);
        Assert.Equal(300, primeroCantidad.Linea.Subtotal);
        Assert.Empty(db.Escrituras);
    }
}
