using Proformas.Application;
using Proformas.Domain;
using Xunit;

namespace Proformas.Application.Tests;

public class AltaLineasTests
{
    internal static readonly Sesion Sesion = new("EMP", "ANA", 2026, 12, "11111111-1111-4111-8111-111111111111");
    private sealed class Permisos(params int[] adicionales) : IPermisos
    {
        public bool PermiteAcceso(int permiso) => permiso is 198 or 243 or 247 or 542 or 543 || adicionales.Contains(permiso);
    }
    internal static AltaLineasService Servicio(Datos db, params int[] adicionales) => new(new Repo(db), new Permisos(adicionales), new ParametrosOptions {
        Par_Emp_PAIS = "GT", VPAR_impu1SR = "S", VPAR_decimalPRE = 2, VPAR_cantdecimal = 2,
        VPAR_tipoprecio = "P", VPAR_Valida_Monto_CF = true, VPAR_costo = "PROMEDIO"
    });
    private static AgregarLineaSolicitud Solicitud(ContextoAltaLinea? contexto = null) => new("PROD01", "UND", 1, 1, contexto);
    private static ContextoAltaLinea Contexto(string nit = "100", bool dolares = false, double cambio = 7.8, double descuento = 0) =>
        new("CLIE", "BOD01", new(2026, 12, 5), "CON", cambio, 1, nit, "Cliente", dolares, descuento);

    [Fact]
    public async Task Alta_graba_y_despues_recalcula_sin_guardar_toda_la_cabecera()
    {
        var db = new Datos();
        var r = await Servicio(db).AgregarAsync(Sesion, "COT", "1", Solicitud(), default);
        Assert.True(r.Insertada); Assert.Equal(117, r.Totales.Total);
        Assert.Equal(new[] { "insertar", "impuestos", "primera" }, db.Escrituras);
        Assert.Equal(100, db.Insertada!.PrecioBase); Assert.Equal(12, db.Insertada.Iva);
        Assert.Equal(5, db.Insertada.Impuesto1); Assert.Equal(1, db.Insertada.CantidadInventario);
    }
    [Fact]
    public async Task Contexto_actual_se_usa_sin_actualizar_cabecera_con_mas_de_una_linea()
    {
        var db = new Datos(); db.Filas.Add(new() { Item = 1, Producto = "OTRO", Subtotal = 100, SubtotalProducto = 100, Iva = 12, Total = 117 });
        var c = Contexto() with { Bodega = "OTRA", TipoCambio = 2, Fecha = new(2027, 1, 1) };
        db.Producto.UsaCambio = true;
        var r = await Servicio(db).AgregarAsync(Sesion, "COT", "1", Solicitud(c) with { Item = 2 }, default);
        Assert.Equal("OTRA", db.Insertada!.Bodega); Assert.Equal(200, db.Insertada.Precio);
        Assert.DoesNotContain("primera", db.Escrituras); Assert.Equal(2, r.Lineas.Count);
    }
    [Theory]
    [InlineData("A", false, null)] [InlineData("I", false, null)] [InlineData("O", true, null)] [InlineData("O", false, "OTRO")]
    public async Task Solo_lectura_no_escribe(string estado, bool cerrado, string? usuario)
    {
        var db = new Datos(); db.Estado.Cabecera.Estatus = estado; db.Estado.Cabecera.UsuarioEnUso = usuario;
        db.Estado = db.Estado with { Cerrado = cerrado };
        await Assert.ThrowsAsync<DocumentoSoloLecturaException>(() => Servicio(db).AgregarAsync(Sesion, "COT", "1", Solicitud(), default));
        Assert.Empty(db.Escrituras);
    }
    [Fact]
    public async Task Falta_producto_no_escribe()
    {
        var db = new Datos { ExisteProducto = false };
        await Assert.ThrowsAsync<RecursoNoEncontradoException>(() => Servicio(db).AgregarAsync(Sesion, "COT", "1", Solicitud(), default));
        Assert.Empty(db.Escrituras);
    }
    [Fact]
    public async Task Maximo_de_lineas_se_valida_antes_de_buscar_producto()
    {
        var db = new Datos(); db.Estado = db.Estado with { MaximoProductos = 0 };
        await Assert.ThrowsAsync<ReglaNegocioException>(() => Servicio(db).AgregarAsync(Sesion, "COT", "1", Solicitud(), default));
        Assert.False(db.ProductoBuscado);
    }
    [Fact]
    public async Task Repetir_producto_esta_permitido_sin_287_648()
    {
        var db = new Datos(); db.Filas.Add(new() { Item = 1, Producto = "PROD01" });
        var r = await Servicio(db).AgregarAsync(Sesion, "COT", "1", Solicitud() with { Item = 2 }, default);
        Assert.True(r.Insertada); Assert.Equal(2, r.Lineas.Count);
    }
    [Fact]
    public async Task Cf_comprueba_total_anterior_no_el_proyectado()
    {
        var db = new Datos(); db.Filas.Add(new() { Item = 1, Producto = "OTRO", Subtotal = 2490, SubtotalProducto = 2490, Total = 2490 });
        var r = await Servicio(db).AgregarAsync(Sesion, "COT", "1", Solicitud(Contexto("CF")) with { Item = 2 }, default);
        Assert.True(r.Totales.Total > 2500);
        await Assert.ThrowsAsync<ReglaNegocioException>(() => Servicio(db).PrepararAsync(Sesion, "COT", "1", new("PROD01", Contexto("CF")), default));
    }
    [Fact]
    public async Task Precio_manual_sin_permiso_y_precio_negativo_no_escriben()
    {
        var db = new Datos();
        await Assert.ThrowsAsync<ReglaNegocioException>(() => Servicio(db).AgregarAsync(Sesion, "COT", "1", Solicitud() with { Precio = 99 }, default));
        await Assert.ThrowsAsync<ReglaNegocioException>(() => Servicio(db, 5).AgregarAsync(Sesion, "COT", "1", Solicitud() with { Precio = -1 }, default));
        Assert.Empty(db.Escrituras);
    }
    [Fact]
    public async Task Maximo_residual_pide_clave_aunque_descuento_inicial_no_supera_maximo_original()
    {
        var db = new Datos(); db.Producto.MaximoDescuento = 20;
        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => Servicio(db).AgregarAsync(Sesion, "COT", "1", Solicitud(Contexto(descuento: 15)) with { Descuento = 10 }, default));
        Assert.Contains("máximo residual", ex.Message); Assert.Empty(db.Escrituras);
    }
    [Fact]
    public async Task Cambio_cero_dolares_no_se_sustituye_por_uno()
    {
        var db = new Datos();
        await Assert.ThrowsAsync<ReglaNegocioException>(() => Servicio(db).AgregarAsync(Sesion, "COT", "1", Solicitud(Contexto(dolares: true, cambio: 0)), default));
        Assert.Empty(db.Escrituras);
    }
    [Fact]
    public async Task Bajo_costo_sin_clave_requiere_confirmacion_explicita()
    {
        var db = new Datos { Costos = new(1000, 100, 1000) };
        await Assert.ThrowsAsync<ConfirmacionCostoException>(() => Servicio(db).AgregarAsync(Sesion, "COT", "1", Solicitud(), default));
        Assert.Empty(db.Escrituras);
        var r = await Servicio(db).AgregarAsync(Sesion, "COT", "1", Solicitud() with { ConfirmarBajoCosto = true }, default);
        Assert.True(r.Insertada);
    }
    [Fact]
    public async Task Bajo_costo_con_clave_rechaza_incluso_si_se_confirma()
    {
        var db = new Datos { Costos = new(1000, 100, 1000), Empresa = new(12, 12, null, "CLAVE", 5) };
        await Assert.ThrowsAsync<ReglaNegocioException>(() => Servicio(db).AgregarAsync(Sesion, "COT", "1", Solicitud() with { ConfirmarBajoCosto = true }, default));
        Assert.Empty(db.Escrituras);
    }
    [Theory]
    [InlineData(99.99, 0)] [InlineData(100, 5)]
    public async Task Umbral_se_aplica_despues_de_insertar(double precio, double impuesto)
    {
        var db = new Datos(); db.Medida.Publico = precio;
        var r = await Servicio(db).AgregarAsync(Sesion, "COT", "1", Solicitud(), default);
        Assert.Equal(impuesto, r.Lineas.Single().Impuesto1);
    }
    [Fact]
    public async Task Descuento_automatico_tiene_su_propia_escritura_despues_del_impuesto()
    {
        var db = new Datos(); db.Rangos = [new(0, 1000, 10)];
        var r = await Servicio(db).AgregarAsync(Sesion, "COT", "1", Solicitud(), default);
        Assert.Equal(105.3, r.Totales.Total, 2);
        Assert.Equal(new[] { "insertar", "impuestos", "descuento", "descuento", "primera" }, db.Escrituras);
    }
    [Fact]
    public async Task Descuento_invalido_no_revierte_el_alta_previa()
    {
        var db = new Datos(); db.Medida.Costo = 110; db.Rangos = [new(0, 1000, 10)];
        var r = await Servicio(db).AgregarAsync(Sesion, "COT", "1", Solicitud(), default);
        Assert.True(r.Insertada); Assert.NotEmpty(r.Advertencias); Assert.Equal(117, r.Totales.Total);
        Assert.DoesNotContain("descuento", db.Escrituras);
    }
    [Fact]
    public async Task Cantidad_cero_no_inventa_rechazo_general_pero_descuento_se_revierte()
    {
        var db = new Datos(); db.Rangos = [new(0, 1000, 10)];
        var r = await Servicio(db).AgregarAsync(Sesion, "COT", "1", Solicitud() with { Cantidad = 0 }, default);
        Assert.True(r.Insertada); Assert.Equal(0, r.Totales.Total); Assert.NotEmpty(r.Advertencias);
    }
    [Fact]
    public async Task Item_existente_no_reintenta_con_otro_numero()
    {
        var db = new Datos(); db.Filas.Add(new() { Item = 1, Producto = "OTRO" });
        var r = await Servicio(db).AgregarAsync(Sesion, "COT", "1", Solicitud(), default);
        Assert.False(r.Insertada); Assert.Single(r.Lineas); Assert.Null(db.Insertada); Assert.NotEmpty(r.Advertencias);
    }
    [Fact]
    public async Task Fallo_posterior_indica_que_la_linea_ya_fue_guardada()
    {
        var db = new Datos { FallaRecalculo = true };
        await Assert.ThrowsAsync<AltaParcialException>(() => Servicio(db).AgregarAsync(Sesion, "COT", "1", Solicitud(), default));
        Assert.NotNull(db.Insertada); Assert.Single(db.Filas);
    }
    [Fact]
    public async Task Preparar_no_filtra_bodega_con_permiso_382_inactivo_y_respeta_permisos_de_edicion()
    {
        var db = new Datos(); var r = await Servicio(db).PrepararAsync(Sesion, "COT", "1", new("PROD01"), default);
        Assert.False(db.FiltraBodega); Assert.False(r.Permisos.Precio); Assert.True(r.Permisos.Descripcion);
        Assert.True(r.Permisos.Descuento); Assert.True(r.Permisos.Iva); Assert.Empty(db.Escrituras);
    }
    [Fact]
    public async Task Cliente_seleccionado_usa_impuesto_del_catalogo_sin_guardar_toda_cabecera()
    {
        var db = new Datos(); db.Estado.Cabecera.Impuesto1 = 0;
        var r = await Servicio(db).AgregarAsync(Sesion, "COT", "1", Solicitud(Contexto() with { ClienteSeleccionado = true }), default);
        Assert.Equal(117, r.Totales.Total);
    }
    [Fact]
    public void Puntos_y_equivalencia_son_calculos_puros()
    {
        Assert.Equal(24, ImportesLineaGt.Alta(new(2, 12, 100, 50, 0, 0, 20, 12, 5)).CantidadInventario);
        Assert.Equal(20, ReglasAltaLinea.Puntos("P", "01", 10, 2, 100, 234, 1.12));
        Assert.Equal(0, ReglasAltaLinea.Puntos("P", "02", 0, 2, 100, 234, 1.12));
        Assert.Equal(2.34, ReglasAltaLinea.Puntos("P", "06", 1, 2, 100, 234, 1.12));
    }

    [Fact]
    public async Task Lista_aplica_factor_y_no_agrega_el_flete_que_el_llamador_VB6_pasa_en_cero()
    {
        var db = new Datos { TipoCliente = "L", ListaPrecios = [new(0, 2, 100, 7, 0, 10, 0, 80, "", "")] };
        var consulta = await Servicio(db).ConsultarPrecioAsync(Sesion, "COT", "1", new("PROD01", "UND", 1), default);
        Assert.Equal(100, consulta.Precio); Assert.Equal(7, consulta.Flete);
        var r = await Servicio(db).AgregarAsync(Sesion, "COT", "1", Solicitud(), default);
        Assert.Equal(117, r.Totales.Total); Assert.Equal(0, db.Insertada!.Flete);
    }
    [Fact]
    public async Task Lista_sin_rango_coincidente_devuelve_cero_sin_sustituir_por_publico()
    {
        var db = new Datos { TipoCliente = "L", ListaPrecios = [new(1, 1, 100, 0, 10, 20, 80, 0, "", "")] };
        var r = await Servicio(db).ConsultarPrecioAsync(Sesion, "COT", "1", new("PROD01", "UND", 1), default);
        Assert.Equal(0, r.Precio); Assert.Equal("L", r.TipoPrecio); Assert.Empty(db.Escrituras);
    }
    [Fact]
    public async Task Oferta_de_lista_no_multiplica_por_factor()
    {
        var db = new Datos { TipoCliente = "L", ListaPrecios = [new(2, 3, 100, 0, 0, 10, 40, 80, "2026-12-01", "2026-12-31")] };
        var r = await Servicio(db).ConsultarPrecioAsync(Sesion, "COT", "1", new("PROD01", "UND", 1), default);
        Assert.Equal(80, r.Precio); Assert.Equal(80, r.Minimo); Assert.Equal("LO", r.TipoPrecio);
    }
    [Fact]
    public async Task Historial_excluido_no_se_sustituye_por_publico()
    {
        var db = new Datos { TipoCliente = "F" };
        await Assert.ThrowsAsync<ReglaNegocioException>(() => Servicio(db).AgregarAsync(Sesion, "COT", "1", Solicitud(), default));
        Assert.Empty(db.Escrituras);
    }
    [Fact]
    public async Task Sustitucion_configurada_de_vendedor_se_valida_antes_del_producto()
    {
        var db = new Datos();
        var service = new AltaLineasService(new Repo(db), new Permisos(), new ParametrosOptions(), new ResultadosFijosOptions { Vendedor_NO_HABILITADA = true });
        await Assert.ThrowsAsync<ReglaNegocioException>(() => service.PrepararAsync(Sesion, "COT", "1", new("PROD01"), default));
        Assert.False(db.ProductoBuscado); Assert.Empty(db.Escrituras);
    }

    private sealed class Repo(Datos datos) : IAltaLineasRepository
    { public Task<IAltaLineasDatos> AbrirAsync(CancellationToken ct) => Task.FromResult<IAltaLineasDatos>(datos); }
    internal sealed class Datos : IAltaLineasDatos
    {
        public EstadoAlta Estado = new(new Cabecera { Tipo = "COT", Numero = "         1", Estatus = "O", Cliente = "CLIE", Bodega = "BOD01", Fecha = new(2026,12,5), Condicion = "CON", TipoCambio = 7.8, Impuesto1 = 5 }, false, false, 0, 20, true, 100);
        public ProductoAlta Producto = new() { Codigo = "PROD01", Descripcion = "Producto", Tipo = "P", Medida = "UND", Iva = 12, MaximoDescuento = 20, Habilitado = true, CalculoEspecial = "001" };
        public MedidaAlta Medida = new() { Codigo = "UND", Equivalencia = 1, Publico = 100, Costo = 50 };
        public EmpresaAlta Empresa = new(12,12,null,"",5);
        public CostosAlta Costos = new(50,6,50);
        public List<LineaDocumento> Filas = [];
        public List<string> Escrituras = [];
        public IReadOnlyList<RangoDescuento> Rangos = [];
        public string TipoCliente = "P";
        public IReadOnlyList<PrecioListaAlta> ListaPrecios = [];
        public LineaDocumento? Insertada;
        public bool ExisteProducto = true, ProductoBuscado, FiltraBodega, FallaRecalculo;
        public bool ExisteMedida = true, FallaDescripcion;
        public LineaDocumento? Modificada;
        public Task<EstadoAlta?> DocumentoAsync(Sesion s, string t, string n, CancellationToken ct) => Task.FromResult<EstadoAlta?>(Estado);
        public Task<IReadOnlyList<LineaDocumento>> LineasAsync(Sesion s, string t, string n, CancellationToken ct) => Task.FromResult<IReadOnlyList<LineaDocumento>>(Filas.ToArray());
        public Task<ProductoAlta?> ProductoAsync(Sesion s, string p, CancellationToken ct) { ProductoBuscado = true; return Task.FromResult(ExisteProducto ? Producto : null); }
        public Task<IReadOnlyList<MedidaAlta>> MedidasAsync(Sesion s, string p, string b, bool filtrar, bool ordenar, CancellationToken ct) { FiltraBodega = filtrar; return Task.FromResult<IReadOnlyList<MedidaAlta>>([Medida]); }
        public Task<ClienteDatos?> ClienteAsync(Sesion s, string c, CancellationToken ct) => Task.FromResult<ClienteDatos?>(new("CLIE","Cliente","100","Cliente","",1,0,5,TipoCliente,"",""));
        public Task<EmpresaAlta> EmpresaAsync(Sesion s, CancellationToken ct) => Task.FromResult(Empresa);
        public Task<CostosAlta> CostosAsync(Sesion s, string p, string b, CancellationToken ct) => Task.FromResult(Costos);
        public Task<IReadOnlyList<PrecioListaAlta>> PreciosListaAsync(Sesion s, string l, string p, string m, bool p286, bool p499, CancellationToken ct) => Task.FromResult(ListaPrecios);
        public Task<IReadOnlyList<RangoDescuento>> DescuentosAsync(Sesion s, string t, CancellationToken ct) => Task.FromResult(Rangos);
        public Task<bool> InsertarAsync(Sesion s, string t, string n, LineaDocumento l, CancellationToken ct) {
            if (Filas.Any(f => f.Item == l.Item)) return Task.FromResult(false);
            Escrituras.Add("insertar"); Insertada = l; Filas.Add(l); return Task.FromResult(true);
        }
        public Task ImpuestosAsync(Sesion s, string t, string n, IReadOnlyList<LineaDocumento> ls, CancellationToken ct) {
            if (FallaRecalculo) throw new InvalidOperationException("SQL simulado");
            Escrituras.Add("impuestos"); foreach(var l in ls) Filas[Filas.FindIndex(f => f.Item == l.Item)] = l; return Task.CompletedTask;
        }
        public Task DescuentosAsync(Sesion s, string t, string n, IReadOnlyList<LineaDocumento> ls, CancellationToken ct) { Escrituras.Add("descuento"); Filas = ls.ToList(); return Task.CompletedTask; }
        public Task CabeceraPrimeraLineaAsync(Sesion s, string t, string n, ContextoAltaLinea c, CancellationToken ct) { Escrituras.Add("primera"); return Task.CompletedTask; }
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        public Task<MedidaAlta?> MedidaModificacionAsync(Sesion s, string p, string m, CancellationToken ct) => Task.FromResult(ExisteMedida ? Medida : null);
        public Task<int> ActualizarImportesAsync(Sesion s, string t, string n, LineaDocumento l, CancellationToken ct) {
            var indice = Filas.FindIndex(f => f.Item == l.Item);
            if (indice < 0) return Task.FromResult(0);
            Escrituras.Add("modificar"); Modificada = l;
            Filas[indice] = l with { Descripcion = Filas[indice].Descripcion };
            return Task.FromResult(1);
        }
        public Task<int> ActualizarDescripcionAsync(Sesion s, string t, string n, int i, string d, CancellationToken ct) {
            if (FallaDescripcion) throw new InvalidOperationException("Fallo de descripción simulado");
            var indice = Filas.FindIndex(f => f.Item == i);
            if (indice < 0) return Task.FromResult(0);
            Escrituras.Add("descripcion"); Filas[indice] = Filas[indice] with { Descripcion = d };
            return Task.FromResult(1);
        }
    }
}
