using Proformas.Application;
using Proformas.Domain;
using Xunit;

namespace Proformas.Application.Tests;

public class CabeceraTests
{
    private static readonly Sesion Sesion = new("EMP", "ANA", 2026, 12, "96b61aa2-401f-4c9e-9ddf-cbb080ee73ee");
    private static CabeceraService Servicio(Transaccion db) => new(new Repo(db), new PermisosPrueba(), new ParametrosOptions { VPAR_impu1SR = "S" });

    private sealed class PermisosPrueba : IPermisos
    {
        public bool PermiteAcceso(int permiso) => permiso is 243 or 247;
    }

    [Fact]
    public async Task Documento_en_uso_por_otra_sesion_es_solo_lectura()
    {
        var db = new Transaccion { Doc = new Cabecera { Tipo = "COT", Numero = "         1", Estatus = "O", UsuarioEnUso = "OTRO" } };
        var result = await Servicio(db).AbrirAsync(Sesion, "COT", "1", default);
        Assert.Equal("navegar", result.Modo);
        Assert.NotNull(result.Motivo);
        Assert.False(db.Tomado);
    }

    [Fact]
    public async Task Documento_libre_se_toma_para_editar()
    {
        var db = new Transaccion { Doc = new Cabecera { Tipo = "COT", Numero = "         1", Estatus = "O", UsuarioEnUso = "" } };
        var result = await Servicio(db).AbrirAsync(Sesion, "COT", "1", default);
        Assert.Equal("modificar", result.Modo);
        Assert.True(db.Tomado);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("FAC", "SAL")]
    [InlineData("COT", "ENT")]
    public async Task Tipo_invalido_se_rechaza_antes_de_consultar_documento(string? tipoDoc, string? tipoTran)
    {
        var db = new Transaccion { Tipo = tipoDoc is null ? null : new TipoApertura(tipoDoc, tipoTran) };
        await Assert.ThrowsAsync<ReglaNegocioException>(() => Servicio(db).AbrirAsync(Sesion, "COT", "1", default));
        Assert.False(db.DocumentoConsultado);
        Assert.False(db.Tomado);
    }

    [Fact]
    public async Task Proforma_inexistente_devuelve_no_encontrado()
    {
        var db = new Transaccion();
        await Assert.ThrowsAsync<RecursoNoEncontradoException>(() => Servicio(db).AbrirAsync(Sesion, "COT", "1", default));
    }

    [Fact]
    public async Task Periodo_cerrado_permanece_en_consulta()
    {
        var db = new Transaccion { Doc = new Cabecera { Numero = "         1", Estatus = "O", Anio = 2026, Mes = 12 }, Cerrado = true };
        var resultado = await Servicio(db).AbrirAsync(Sesion, "COT", "1", default);
        Assert.Equal("navegar", resultado.Modo);
        Assert.Contains("cerrado", resultado.Motivo);
        Assert.False(db.Tomado);
        Assert.False(db.RecalculoSolicitado);
    }

    [Fact]
    public async Task Mismo_usuario_puede_abrir_documento_en_uso()
    {
        var db = new Transaccion { Doc = new Cabecera { Numero = "         1", Estatus = "O", UsuarioEnUso = Sesion.Identidad, Anio = 2026, Mes = 12 } };
        var resultado = await Servicio(db).AbrirAsync(Sesion, "COT", "1", default);
        Assert.Equal("modificar", resultado.Modo);
        Assert.Null(resultado.Advertencia);
        Assert.True(db.Tomado);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Periodo_distinto_advierte_sin_cambiar_la_regla_de_cierre(bool cerrado)
    {
        var db = new Transaccion { Doc = new Cabecera { Numero = "         1", Estatus = "O", Anio = 2025, Mes = 11 }, Cerrado = cerrado };
        var resultado = await Servicio(db).AbrirAsync(Sesion, "COT", "1", default);
        Assert.Contains("11/2025", resultado.Advertencia);
        Assert.Equal(cerrado ? "navegar" : "modificar", resultado.Modo);
    }

    [Fact]
    public async Task Estado_finalizado_no_muestra_aviso_de_periodo_distinto()
    {
        var db = new Transaccion { Doc = new Cabecera { Numero = "         1", Estatus = "F", Anio = 2025, Mes = 11 } };
        var resultado = await Servicio(db).AbrirAsync(Sesion, "COT", "1", default);
        Assert.Null(resultado.Advertencia);
        Assert.Equal("navegar", resultado.Modo);
    }

    [Fact]
    public async Task Abrir_usa_fecha_documento_si_no_hay_vencimiento()
    {
        var fecha = new DateTime(2026, 12, 4);
        var db = new Transaccion { Doc = new Cabecera { Numero = "         1", Estatus = "O", Fecha = fecha } };
        var resultado = await Servicio(db).AbrirAsync(Sesion, "COT", "1", default);
        Assert.Equal(fecha, resultado.Cabecera.Vencimiento);
    }

    [Fact]
    public async Task Abrir_conserva_vencimiento_existente()
    {
        var vencimiento = new DateTime(2027, 1, 3);
        var db = new Transaccion { Doc = new Cabecera { Numero = "         1", Estatus = "O", Fecha = new DateTime(2026, 12, 4), Vencimiento = vencimiento } };
        var resultado = await Servicio(db).AbrirAsync(Sesion, "COT", "1", default);
        Assert.Equal(vencimiento, resultado.Cabecera.Vencimiento);
    }

    [Fact]
    public async Task Abrir_incluye_datos_derivados_del_cliente()
    {
        var cliente = new ClienteDatos("CLIE", "Cliente", "CF", "Cliente", "Dirección", 1, 30, 5, "P", "L1", "A");
        var db = new Transaccion { Doc = new Cabecera { Numero = "         1", Estatus = "O", Cliente = "CLIE" }, Cliente = cliente };
        var resultado = await Servicio(db).AbrirAsync(Sesion, "COT", "1", default);
        Assert.Equal(30, resultado.Cliente!.DiasCredito);
        Assert.Equal("L1", resultado.Cliente.Lista);
        Assert.Equal(5, resultado.Cliente.Impuesto1);
    }

    [Fact]
    public async Task Abrir_permite_consultar_documento_si_cliente_ya_no_existe()
    {
        var db = new Transaccion { Doc = new Cabecera { Numero = "         1", Estatus = "O", Cliente = "CLIE" } };
        var resultado = await Servicio(db).AbrirAsync(Sesion, "COT", "1", default);
        Assert.Null(resultado.Cliente);
        Assert.Equal("CLIE", resultado.Cabecera.Cliente);
    }

    [Fact]
    public async Task Seleccionar_cliente_valido_persiste_codigo_antes_de_guardar_cabecera()
    {
        var cliente = new ClienteDatos("CLIE", "Cliente", "CF", "Cliente", "", 1, 30, 5, "P", "L1", "A");
        var db = new Transaccion { Doc = new Cabecera { Numero = "         1", Estatus = "O", UsuarioEnUso = Sesion.Identidad }, Cliente = cliente };
        var resultado = await Servicio(db).SeleccionarClienteAsync(Sesion, "COT", "1", " clie ", default);
        Assert.Equal("CLIE", db.ClienteSeleccionado);
        Assert.Equal("CLIE", resultado.Codigo);
        Assert.False(db.Guardado);
    }

    [Theory]
    [InlineData("I01")]
    [InlineData("I02")]
    [InlineData("I03")]
    public async Task Seleccionar_cliente_restringido_no_modifica_documento(string categoria)
    {
        var cliente = new ClienteDatos("CLIE", "Cliente", "CF", "Cliente", "", 1, 0, 0, "P", "", categoria);
        var db = new Transaccion { Doc = new Cabecera { Numero = "         1", Estatus = "O", UsuarioEnUso = Sesion.Identidad }, Cliente = cliente };
        await Assert.ThrowsAsync<ReglaNegocioException>(() => Servicio(db).SeleccionarClienteAsync(Sesion, "COT", "1", "CLIE", default));
        Assert.Null(db.ClienteSeleccionado);
    }

    [Theory]
    [InlineData("CON", false, 5)]
    [InlineData("CRE", true, 8)]
    public async Task Cambiar_condicion_recalcula_con_impuesto_actual(string condicion, bool clienteSeleccionado, double esperado)
    {
        var cliente = new ClienteDatos("CLIE", "Cliente", "CF", "Cliente", "", 1, 30, 8, "P", "", "A");
        var db = new Transaccion { Doc = new Cabecera { Numero = "         1", Estatus = "O", UsuarioEnUso = Sesion.Identidad, Cliente = "CLIE", Impuesto1 = 5 }, Cliente = cliente, SubtotalGravado = 100 };
        await Servicio(db).RecalcularCondicionAsync(Sesion, "COT", "1", new RecalculoCondicionSolicitud(condicion, clienteSeleccionado), default);
        Assert.True(db.RecalculoSolicitado);
        Assert.Equal(esperado, Assert.Single(db.ImpuestosCalculados).Impuesto);
        Assert.True(db.LineasLeidasDespuesDeRecalculo);
        Assert.False(db.Guardado);
    }

    [Fact]
    public async Task Cambiar_condicion_documento_en_uso_no_recalcula()
    {
        var db = new Transaccion { Doc = new Cabecera { Numero = "         1", Estatus = "O", UsuarioEnUso = "OTRO" } };
        await Assert.ThrowsAsync<DocumentoSoloLecturaException>(() => Servicio(db).RecalcularCondicionAsync(Sesion, "COT", "1", new RecalculoCondicionSolicitud("CRE", false), default));
        Assert.False(db.RecalculoSolicitado);
    }

    [Fact]
    public async Task Actualizar_sin_propiedad_devuelve_conflicto()
    {
        var db = new Transaccion { Doc = new Cabecera { Tipo = "COT", Numero = "         1", Estatus = "O", UsuarioEnUso = "OTRO" } };
        var solicitud = new CabeceraSolicitud("CLIE", 1, "BOD01", new DateTime(2026, 12, 4), "CON", 1, "CF", "Cliente", "", "");
        await Assert.ThrowsAsync<DocumentoSoloLecturaException>(() => Servicio(db).ActualizarAsync(Sesion, "COT", "1", solicitud, default));
        Assert.False(db.Guardado);
    }

    [Theory]
    [InlineData("CON", 0)]
    [InlineData("CRE", 30)]
    public async Task Actualizar_deriva_dias_de_la_condicion_y_el_cliente(string condicion, int diasEsperados)
    {
        var cliente = new ClienteDatos("CLIE", "Cliente", "CF", "Cliente", "", 1, 30, 5, "P", "L1", "A");
        var db = new Transaccion { Doc = new Cabecera { Numero = "         1", Estatus = "O", UsuarioEnUso = Sesion.Identidad }, Cliente = cliente };
        var solicitud = new CabeceraSolicitud("CLIE", 1, "BOD01", new DateTime(2026, 12, 4), condicion, 1, "CF", "Cliente", "", "");
        await Servicio(db).ActualizarAsync(Sesion, "COT", "1", solicitud, default);
        Assert.True(db.Guardado);
        Assert.Equal(diasEsperados, db.DiasGuardados);
    }

    [Fact]
    public async Task Actualizar_comprueba_vendedor_antes_de_bodega()
    {
        var cliente = new ClienteDatos("CLIE", "Cliente", "CF", "Cliente", "", 1, 30, 5, "P", "", "A");
        var db = new Transaccion { Doc = new Cabecera { Numero = "         1", Estatus = "O", UsuarioEnUso = Sesion.Identidad }, Cliente = cliente, VendedorExiste = false };
        var solicitud = new CabeceraSolicitud("CLIE", 99, "NOEXISTE", new DateTime(2026, 12, 4), "CON", 1, "CF", "Cliente", "", "");
        var error = await Assert.ThrowsAsync<ReglaNegocioException>(() => Servicio(db).ActualizarAsync(Sesion, "COT", "1", solicitud, default));
        Assert.Contains("vendedor", error.Message);
        Assert.False(db.BodegaConsultada);
    }

    [Fact]
    public async Task Guardar_cabecera_no_agrega_otra_validacion_de_bodega_ni_exige_marca_propia()
    {
        var cliente = new ClienteDatos("CLIE", "Cliente", "CF", "Cliente", "", 1, 0, 0, "P", "", "A");
        var db = new Transaccion { Doc = new Cabecera { Numero = "         1", Estatus = "O", UsuarioEnUso = "" }, Cliente = cliente };
        var solicitud = new CabeceraSolicitud("CLIE", 1, "BOD01", new DateTime(2026, 12, 4), "CON", 1, "CF", "Cliente", "", "");
        await Servicio(db).ActualizarAsync(Sesion, "COT", "1", solicitud, default);
        Assert.True(db.Guardado);
        Assert.False(db.BodegaConsultada);
    }

    [Fact]
    public async Task Guardar_sin_cambiar_cliente_condicion_ni_fecha_conserva_dias_vencimiento_e_impuesto()
    {
        var fecha = new DateTime(2026, 12, 4);
        var vencimiento = new DateTime(2027, 1, 18);
        var cliente = new ClienteDatos("CLIE", "Cliente", "CF", "Cliente", "", 1, 30, 8, "P", "", "A");
        var db = new Transaccion { Doc = new Cabecera { Numero = "         1", Estatus = "O", UsuarioEnUso = Sesion.Identidad, Cliente = "CLIE", Fecha = fecha, Vencimiento = vencimiento, Condicion = "CRE", DiasCredito = 45, Impuesto1 = 5 }, Cliente = cliente };
        var solicitud = new CabeceraSolicitud("CLIE", 1, "BOD01", fecha, "CRE", 1, "CF", "Cliente", "", "");
        await Servicio(db).ActualizarAsync(Sesion, "COT", "1", solicitud, default);
        Assert.Equal(45, db.DiasGuardados);
        Assert.Equal(vencimiento, db.VencimientoGuardado);
        Assert.Equal(5, db.ImpuestoGuardado);
    }

    [Fact]
    public async Task Guardar_cliente_seleccionado_usa_sus_dias_e_impuesto()
    {
        var fecha = new DateTime(2026, 12, 4);
        var cliente = new ClienteDatos("CLIE", "Cliente", "CF", "Cliente", "", 1, 30, 8, "P", "", "A");
        var db = new Transaccion { Doc = new Cabecera { Numero = "         1", Estatus = "O", UsuarioEnUso = Sesion.Identidad, Cliente = "CLIE", Fecha = fecha, Condicion = "CRE", DiasCredito = 45, Impuesto1 = 5 }, Cliente = cliente };
        var solicitud = new CabeceraSolicitud("CLIE", 1, "BOD01", fecha, "CRE", 1, "CF", "Cliente", "", "", ClienteSeleccionado: true);
        await Servicio(db).ActualizarAsync(Sesion, "COT", "1", solicitud, default);
        Assert.Equal(30, db.DiasGuardados);
        Assert.Equal(fecha.AddDays(30), db.VencimientoGuardado);
        Assert.Equal(8, db.ImpuestoGuardado);
    }

    [Theory]
    [InlineData("CRE", 30)]
    [InlineData("CON", 0)]
    public async Task Cambiar_condicion_usa_dias_correspondientes(string condicion, int dias)
    {
        var fecha = new DateTime(2026, 12, 4);
        var cliente = new ClienteDatos("CLIE", "Cliente", "CF", "Cliente", "", 1, 30, 8, "P", "", "A");
        var anterior = condicion == "CRE" ? "CON" : "CRE";
        var db = new Transaccion { Doc = new Cabecera { Numero = "         1", Estatus = "O", UsuarioEnUso = Sesion.Identidad, Cliente = "CLIE", Fecha = fecha, Condicion = anterior, DiasCredito = 45, Impuesto1 = 5 }, Cliente = cliente };
        var solicitud = new CabeceraSolicitud("CLIE", 1, "BOD01", fecha, condicion, 1, "CF", "Cliente", "", "");
        await Servicio(db).ActualizarAsync(Sesion, "COT", "1", solicitud, default);
        Assert.Equal(dias, db.DiasGuardados);
        Assert.Equal(fecha.AddDays(dias), db.VencimientoGuardado);
        Assert.Equal(5, db.ImpuestoGuardado);
    }

    [Theory]
    [InlineData("CRE", 30)]
    [InlineData("CON", 0)]
    public async Task Seleccionar_condicion_y_volver_a_la_original_reasigna_dias(string condicion, int diasEsperados)
    {
        var fecha = new DateTime(2026, 12, 4);
        var cliente = new ClienteDatos("CLIE", "Cliente", "CF", "Cliente", "", 1, 30, 8, "P", "", "A");
        var db = new Transaccion { Doc = new Cabecera { Numero = "         1", Estatus = "O", UsuarioEnUso = Sesion.Identidad, Cliente = "CLIE", Fecha = fecha, Condicion = condicion, DiasCredito = 45, Vencimiento = fecha.AddDays(45), Impuesto1 = 5 }, Cliente = cliente };
        var solicitud = new CabeceraSolicitud("CLIE", 1, "BOD01", fecha, condicion, 1, "CF", "Cliente", "", "", CondicionSeleccionada: true);
        await Servicio(db).ActualizarAsync(Sesion, "COT", "1", solicitud, default);
        Assert.Equal(diasEsperados, db.DiasGuardados);
        Assert.Equal(fecha.AddDays(diasEsperados), db.VencimientoGuardado);
        Assert.Equal(5, db.ImpuestoGuardado);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Fecha_fuera_del_periodo_requiere_decision_explicita(bool confirmar)
    {
        var cliente = new ClienteDatos("CLIE", "Cliente", "CF", "Cliente", "", 1, 30, 5, "P", "", "A");
        var db = new Transaccion { Doc = new Cabecera { Numero = "         1", Estatus = "O", UsuarioEnUso = Sesion.Identidad }, Cliente = cliente };
        var solicitud = new CabeceraSolicitud("CLIE", 1, "BOD01", new DateTime(2026, 11, 4), "CON", 1, "CF", "Cliente", "", "", ConfirmarFechaFueraPeriodo: confirmar);
        if (!confirmar)
        {
            await Assert.ThrowsAsync<ConfirmacionFechaException>(() => Servicio(db).ActualizarAsync(Sesion, "COT", "1", solicitud, default));
            Assert.False(db.Guardado);
        }
        else
        {
            await Servicio(db).ActualizarAsync(Sesion, "COT", "1", solicitud, default);
            Assert.True(db.Guardado);
        }
    }

    [Theory]
    [InlineData("A")]
    [InlineData("I")]
    [InlineData("F")]
    [InlineData("T")]
    public async Task Abrir_documento_no_editable_no_lo_toma(string estatus)
    {
        var db = new Transaccion { Doc = new Cabecera { Numero = "         1", Estatus = estatus } };
        var resultado = await Servicio(db).AbrirAsync(Sesion, "COT", "1", default);
        Assert.Equal("navegar", resultado.Modo);
        Assert.False(db.Tomado);
        Assert.False(db.RecalculoSolicitado);
    }

    [Theory]
    [InlineData(99.99, false)]
    [InlineData(100.0, true)]
    public async Task Abrir_editable_recalcula_impuesto_antes_de_leer_lineas(double subtotal, bool aplica)
    {
        var db = new Transaccion { Doc = new Cabecera { Numero = "         1", Estatus = "O", Impuesto1 = 5 }, SubtotalGravado = subtotal };
        await Servicio(db).AbrirAsync(Sesion, "COT", "1", default);
        Assert.True(db.RecalculoSolicitado);
        Assert.Equal(aplica ? 5 : 0, Assert.Single(db.ImpuestosCalculados).Impuesto);
        Assert.True(db.LineasLeidasDespuesDeRecalculo);
    }

    private sealed class Repo(Transaccion db) : ICabeceraRepository
    {
        public Task<ICabeceraTransaccion> IniciarAsync(CancellationToken ct) => Task.FromResult<ICabeceraTransaccion>(db);
    }
    private sealed class Transaccion : ICabeceraTransaccion
    {
        public Cabecera? Doc { get; init; }
        public TipoApertura? Tipo { get; init; } = new("COT", "SAL");
        public bool Cerrado { get; init; }
        public bool VendedorExiste { get; init; } = true;
        public bool BodegaConsultada { get; private set; }
        public bool DocumentoConsultado { get; private set; }
        public ClienteDatos? Cliente { get; init; }
        public string? ClienteSeleccionado { get; private set; }
        public bool Tomado { get; private set; }
        public bool Guardado { get; private set; }
        public int DiasGuardados { get; private set; }
        public DateTime? VencimientoGuardado { get; private set; }
        public double ImpuestoGuardado { get; private set; }
        public double SubtotalGravado { get; init; }
        public bool RecalculoSolicitado { get; private set; }
        public IReadOnlyList<ImpuestoDocumentoCalculado> ImpuestosCalculados { get; private set; } = [];
        public bool LineasLeidasDespuesDeRecalculo { get; private set; }
        public Task<TipoApertura?> ObtenerTipoAsync(Sesion s, string t, CancellationToken ct) => Task.FromResult(Tipo);
        public Task<Cabecera?> BuscarAsync(Sesion s, string t, string n, CancellationToken ct) { DocumentoConsultado = true; return Task.FromResult(Doc); }
        public Task<bool> CierreAsync(Sesion s, CancellationToken ct) => Task.FromResult(Cerrado);
        public Task<IReadOnlyList<LineaConsulta>> LineasAsync(Sesion s, string t, string n, CancellationToken ct) { LineasLeidasDespuesDeRecalculo = RecalculoSolicitado; return Task.FromResult<IReadOnlyList<LineaConsulta>>([]); }
        public Task<IReadOnlyList<FilaImpuestoDocumento>> LeerImpuestosAsync(Sesion s, string t, string n, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<FilaImpuestoDocumento>>([new(1, SubtotalGravado, 0, SubtotalGravado, 0, 12)]);
        public Task GuardarImpuestosAsync(Sesion s, string t, string n, IReadOnlyList<ImpuestoDocumentoCalculado> filas, CancellationToken ct)
        { RecalculoSolicitado = true; ImpuestosCalculados = filas; return Task.CompletedTask; }
        public Task<ClienteDatos?> ClienteAsync(Sesion s, string c, CancellationToken ct) => Task.FromResult(Cliente);
        public Task<int> SeleccionarClienteAsync(Sesion s, string t, string n, string c, CancellationToken ct) { ClienteSeleccionado = c; return Task.FromResult(1); }
        public Task<bool> VendedorAsync(Sesion s, int v, CancellationToken ct) => Task.FromResult(VendedorExiste);
        public Task<string?> NombreVendedorAsync(Sesion s, int v, CancellationToken ct) => Task.FromResult<string?>(VendedorExiste ? "Vendedor de prueba" : null);
        public Task<bool> BodegaAsync(Sesion s, string b, CancellationToken ct) { BodegaConsultada = true; return Task.FromResult(true); }
        public Task<int> TomarAsync(Sesion s, string t, string n, string i, CancellationToken ct) { Tomado = true; return Task.FromResult(1); }
        public Task<int> ActualizarAsync(Sesion s, string t, string n, string i, CabeceraSolicitud d, ClienteDatos c, int dias, DateTime? vencimiento, double impuesto, CancellationToken ct) { Guardado = true; DiasGuardados = dias; VencimientoGuardado = vencimiento; ImpuestoGuardado = impuesto; return Task.FromResult(1); }
        public Task ConfirmarAsync(CancellationToken ct) => Task.CompletedTask;
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
