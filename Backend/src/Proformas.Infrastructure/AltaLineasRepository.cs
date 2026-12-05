using Dapper;
using Microsoft.Data.SqlClient;
using Proformas.Application;
using Proformas.Domain;
using System.Text.Json;

namespace Proformas.Infrastructure;

public sealed class AltaLineasRepository(ConexionSql conexiones) : IAltaLineasRepository
{
    public async Task<IAltaLineasDatos> AbrirAsync(CancellationToken ct)
    {
        var conexion = conexiones.Crear();
        try { await conexion.OpenAsync(ct); return new AltaLineasSql(conexion); }
        catch { await conexion.DisposeAsync(); throw; }
    }
}

// Sin transacción global: AGREGAproducto confirma su inserción antes de BTNllenaprod.
internal sealed class AltaLineasSql(SqlConnection conexion) : IAltaLineasDatos
{
    private sealed record ConfigDocumento(bool Dolares, double Descuento, int MaximoProductos, bool ValidaCf, double MaximoDescuentoDocumento);
    private static object Clave(Sesion s, string tipo, string numero) => new { s.Empresa, s.Anio, s.Mes, Tipo = tipo, Numero = numero };
    public async Task<EstadoAlta?> DocumentoAsync(Sesion s, string tipo, string numero, CancellationToken ct)
    {
        using var datos = await conexion.QueryMultipleAsync(new CommandDefinition("""
            SELECT d.CODDOC Tipo,d.DOC_NUMERO Numero,d.DOC_ANO Anio,d.DOC_MES Mes,d.DOC_ESTATUS Estatus,
              d.USUARIOENUSO UsuarioEnUso,d.DOC_FECHA Fecha,d.DOC_FVENCE Vencimiento,d.NITCLIE Cliente,
              d.DOC_NIT NitFactura,d.DOC_NOMREF NombreFactura,d.BODEGASALIDA Bodega,d.CODVEN Vendedor,
              d.DOC_DIASCREDITO DiasCredito,d.DOC_CONTADOCREDITO Condicion,d.DOC_TIPOCAMBIO TipoCambio,
              d.DOC_IMPUESTO1 Impuesto1,d.DOC_TOTALVENTA Total
            FROM dbo.DOCUMENTOS d JOIN dbo.TIPODOCUMENTOS t ON t.EMP_NIT=d.EMP_NIT AND t.CODDOC=d.CODDOC
            WHERE d.EMP_NIT=@Empresa AND d.CODDOC=@Tipo AND d.DOC_NUMERO=@Numero AND t.TIPODOC='COT' AND t.TIPOTRAN='SAL';
            SELECT CAST(CASE WHEN d.DOC_DOLARES IN (-1,1) THEN 1 ELSE 0 END AS bit) Dolares,
              ISNULL(d.DOC_PORDESCUFAC,0) Descuento, t.MAXIMOPRODUCTOS MaximoProductos,
              t.TD_VALIDA_MONTO_CF ValidaCf,t.PAR_PORMAXIMOFAC MaximoDescuentoDocumento
            FROM dbo.DOCUMENTOS d JOIN dbo.TIPODOCUMENTOS t ON t.EMP_NIT=d.EMP_NIT AND t.CODDOC=d.CODDOC
            WHERE d.EMP_NIT=@Empresa AND d.CODDOC=@Tipo AND d.DOC_NUMERO=@Numero;
            SELECT COUNT(*) FROM dbo.CIERRES WHERE EMP_NIT=@Empresa AND CIERRE_ANO=@Anio AND CIERRE_MES=@Mes;
            """, Clave(s, tipo, numero), cancellationToken: ct));
        var cabecera = await datos.ReadSingleOrDefaultAsync<Cabecera>();
        var config = await datos.ReadSingleOrDefaultAsync<ConfigDocumento>();
        var cierre = await datos.ReadSingleAsync<int>();
        return cabecera is null || config is null ? null : new(cabecera, cierre > 0, config.Dolares, config.Descuento,
            config.MaximoProductos, config.ValidaCf, config.MaximoDescuentoDocumento);
    }
    public async Task<IReadOnlyList<LineaDocumento>> LineasAsync(Sesion s, string tipo, string numero, CancellationToken ct) =>
        (await conexion.QueryAsync<LineaDocumento>(new CommandDefinition("""
            SELECT d.DOC_ITEM Item,d.CODPROD Producto,d.DESCRIPCION Descripcion,d.CODMEDIDA Medida,
              d.BODEGASALIDA Bodega,p.TIPOPROD TipoProducto,d.TIPOCLIE TipoPrecio,d.LISTA Lista,
              d.CANTIDAD Cantidad,d.EQUIVALE Equivalencia,d.CANTIDADINV CantidadInventario,
              d.PRECIO Precio,d.PRODPRECIO PrecioBase,d.PRECIO_ORIGEN PrecioOriginal,d.PRECIOMINIMO_ORIGEN PrecioMinimo,
              d.TIPOCAMBIO TipoCambio,d.SUBTOTAL Subtotal,d.PORDESCUPROD PorcentajeDescuentoProducto,
              d.DESCUENTOPROD DescuentoProducto,d.SUBTOTALPROD SubtotalProducto,
              d.PORDESCUFAC PorcentajeDescuentoDocumento,d.DESCUENTOFAC DescuentoDocumento,d.TOTALDESCUENTO DescuentoTotal,
              d.PORIVA PorcentajeIva,d.VALORIVA Iva,d.VALORIMPU1 Impuesto1,d.TOTALPRECIO Total,
              d.COSTO Costo,d.TOTALCOSTO TotalCosto,d.COSTOINV CostoInventario,d.TOTALCOSTOINV TotalCostoInventario,
              d.COSTOINVDOL CostoInventarioDolares,d.TOTALCOSTOINVDOL TotalCostoInventarioDolares,
              d.COSTOINVBOD CostoBodega,d.TOTCOSINVBOD TotalCostoBodega,d.PRECIOFIN PrecioFin,d.TOTALPRECIOFIN TotalPrecioFin,
              d.FLETE Flete,d.TOTALPUNTOS Puntos,d.PRE_IDB PrecioIdb,d.POR_IDB PorcentajeIdb,d.VALOR_IDB ValorIdb,
              d.IMPCOMBUSTIBLE ImpuestoCombustible,d.PORTIMBREPRENSA PorcentajeTimbre,d.VALORTIMBREPRENSA Timbre,
              p.PORDESCUMAXIMO MaximoDescuento,p.PRODEXENTO Exento
            FROM dbo.DOCPRODUCTOS d LEFT JOIN dbo.PRODUCTOS p ON p.EMP_NIT=d.EMP_NIT AND p.CODPROD=d.CODPROD
            WHERE d.EMP_NIT=@Empresa AND d.CODDOC=@Tipo AND d.DOC_NUMERO=@Numero ORDER BY d.DOC_ITEM DESC
            """, Clave(s, tipo, numero), cancellationToken: ct))).AsList();

    public Task<ProductoAlta?> ProductoAsync(Sesion s, string codigo, CancellationToken ct) =>
        conexion.QuerySingleOrDefaultAsync<ProductoAlta>(new CommandDefinition("""
            SELECT CODPROD Codigo,DESPROD Descripcion,TIPOPROD Tipo,PORCENTAJEIVA Iva,
              PORDESCUMAXIMO MaximoDescuento,PRODTIPOCAMBIO UsaCambio,
              CAST(CASE WHEN NOHABILITADO=0 THEN 1 ELSE 0 END AS bit) Habilitado,BAJOCOSTO BajoCosto,
              ESCALA Escala,FECHAINIOFERTA InicioOferta,FECHAFINOFERTA FinOferta,CALCULOESPECIAL CalculoEspecial,
              CANTIDADDECIMAL DecimalesCantidad,PRODEXENTO Exento,PRECIOTPRENSA PrecioConTimbre,PORCENTAJETPRENSA PorcentajeTimbre
            FROM dbo.PRODUCTOS WHERE EMP_NIT=@Empresa AND CODPROD=@Codigo
            """, new { s.Empresa, Codigo = codigo }, cancellationToken: ct));

    public async Task<IReadOnlyList<MedidaAlta>> MedidasAsync(Sesion s, string producto, string bodega,
        bool filtrarBodega, bool ordenarEquivalencia, CancellationToken ct) =>
        (await conexion.QueryAsync<MedidaAlta>(new CommandDefinition("""
            SELECT m.CODMEDIDA Codigo,u.DESMEDIDA Descripcion,m.EQUIVALE Equivalencia,m.COSTO Costo,
              m.PRECIO Publico,m.ESCALA Escala,m.OFERTA Oferta,m.ESPECIAL Especial,m.MAYORISTA Mayorista,
              m.PRECIOFIN PrecioFin,m.PUNTOS Puntos,m.CALCULOPUNTOS TipoPuntos,
              m.PRECIOIDB PrecioIdb,m.PORCENTAJEIDB PorcentajeIdb,m.PRECIOIDP PrecioIdp
            FROM dbo.PRECIOS m LEFT JOIN dbo.MEDIDAS u ON u.EMP_NIT=m.EMP_NIT AND u.CODMEDIDA=m.CODMEDIDA
            WHERE m.EMP_NIT=@Empresa AND m.CODPROD=@Producto AND m.VENTAMEDIDA=1
              AND (@FiltrarBodega=0 OR NOT EXISTS (SELECT 1 FROM dbo.MEDIDANOHABILITADA n
                WHERE n.EMP_NIT=m.EMP_NIT AND n.CODPROD=m.CODPROD AND n.CODMEDIDA=m.CODMEDIDA AND n.CODBODEGA=@Bodega))
            ORDER BY CASE WHEN @OrdenarEquivalencia=1 THEN m.EQUIVALE END,m.CODMEDIDA
            """, new { s.Empresa, Producto = producto, Bodega = bodega, FiltrarBodega = filtrarBodega, OrdenarEquivalencia = ordenarEquivalencia }, cancellationToken: ct))).AsList();

    public Task<ClienteDatos?> ClienteAsync(Sesion s, string codigo, CancellationToken ct) =>
        conexion.QuerySingleOrDefaultAsync<ClienteDatos>(new CommandDefinition("""
            SELECT NITCLIE Codigo,NOMCLIE Nombre,NITFACTURA NitFactura,NOMFAC NombreFactura,DIRCLIE Direccion,
              CODVEN Vendedor,DIASCREDITO DiasCredito,IMPUESTO1 Impuesto1,TIPOCLIE TipoPrecio,LISTA Lista,CODTIPOCLIE Categoria
            FROM dbo.CLIENTES WHERE EMP_NIT=@Empresa AND NITCLIE=@Codigo
            """, new { s.Empresa, Codigo = codigo }, cancellationToken: ct));

    public async Task<EmpresaAlta> EmpresaAsync(Sesion s, CancellationToken ct) =>
        await conexion.QuerySingleOrDefaultAsync<EmpresaAlta>(new CommandDefinition("""
            SELECT CONVERT(float,ISNULL(PAR_IVAANTERIOR,0)) IvaAnterior,CONVERT(float,ISNULL(PAR_IVAACTUAL,0)) IvaActual,
              PAR_FECHANUEVOIVA CambioIva,CLAVECOSTOPRECIO ClaveCosto,DECIMALCOSTO DecimalesCosto
            FROM dbo.EMPRESAS WHERE EMP_NIT=@Empresa
            """, s, cancellationToken: ct)) ?? throw new ReglaNegocioException("No se recuperaron los parámetros de la empresa.");

    public async Task<CostosAlta> CostosAsync(Sesion s, string producto, string bodega, CancellationToken ct)
    {
        using var datos = await conexion.QueryMultipleAsync(new CommandDefinition("""
            SELECT ISNULL(COSTOFINAL,0) Promedio,ISNULL(COSTOFINDOL,0) Dolares FROM dbo.PRODCOSTOS
            WHERE EMP_NIT=@Empresa AND INV_ANO=@Anio AND INV_MES=@Mes AND CODPROD=@Producto;
            SELECT ISNULL(COSTOFINAL,0) FROM dbo.INVSALDO WHERE EMP_NIT=@Empresa AND INV_ANO=@Anio AND INV_MES=@Mes
              AND CODBODEGA=@Bodega AND CODPROD=@Producto AND NOLOTE='SN';
            """, new { s.Empresa, s.Anio, s.Mes, Producto = producto, Bodega = bodega }, cancellationToken: ct));
        var costo = await datos.ReadSingleOrDefaultAsync<(double Promedio, double Dolares)>();
        var bod = await datos.ReadSingleOrDefaultAsync<double>();
        return new(costo.Promedio, costo.Dolares, bod);
    }
    public async Task<IReadOnlyList<PrecioListaAlta>> PreciosListaAsync(Sesion s, string lista, string producto,
        string medida, bool permiso286, bool permiso499, CancellationToken ct) =>
        (await conexion.QueryAsync<PrecioListaAlta>(new CommandDefinition("""
            SELECT l.FACTORCONTADO Contado,l.FACTORCREDITO Credito,p.LPRECIO Precio,p.FLETE Flete,
              r.RANGOINICIAL Inicial,r.RANGOFINAL Final,p.MPRECIO Minimo,p.OFEPRECIO Oferta,
              p.OFEFECHAINI InicioOferta,p.OFEFECHAFIN FinOferta
            FROM dbo.LISTAS l LEFT JOIN dbo.LISTAPRECIOS p ON p.EMP_NIT=l.EMP_NIT AND p.LISTA=l.LISTA
            LEFT JOIN dbo.RANGOS r ON r.EMP_NIT=p.EMP_NIT AND r.CODRANGO=p.RANGO
            WHERE l.EMP_NIT=@Empresa AND l.LISTA=@Lista AND p.CODPROD=@Producto
              AND (@Permiso286=0 OR p.RANGO=@Medida)
              AND (@Permiso286=1 OR @Permiso499=0 OR p.UMEDIDA=@Medida)
            """, new { s.Empresa, Lista = lista, Producto = producto, Medida = medida, Permiso286 = permiso286, Permiso499 = permiso499 }, cancellationToken: ct))).AsList();

    public async Task<IReadOnlyList<RangoDescuento>> DescuentosAsync(Sesion s, string tipo, CancellationToken ct) =>
        (await conexion.QueryAsync<RangoDescuento>(new CommandDefinition("SELECT VALORINICIAL Inicial,VALORFINAL Final,DESCUENTO Descuento FROM dbo.DESCUENTOS WHERE EMP_NIT=@Empresa AND CODDOC=@Tipo ORDER BY VALORINICIAL", new { s.Empresa, Tipo = tipo }, cancellationToken: ct))).AsList();

    public async Task<bool> InsertarAsync(Sesion s, string tipo, string numero, LineaDocumento l, CancellationToken ct)
    {
        var p = new DynamicParameters(l);
        p.Add("Empresa", s.Empresa); p.Add("Anio", s.Anio); p.Add("Mes", s.Mes); p.Add("Tipo", tipo); p.Add("Numero", numero);
        // TIPOVENTA no existe en el DDL entregado: omisión explícita en ANALISIS, sin crear columnas.
        // El resto de las asignaciones activas de rs.AddNew se conserva; campos no asignados usan defaults.
        try
        {
            return await conexion.ExecuteScalarAsync<int>(new CommandDefinition("""
                IF EXISTS (SELECT 1 FROM dbo.DOCPRODUCTOS WHERE EMP_NIT=@Empresa AND CODDOC=@Tipo AND DOC_NUMERO=@Numero AND DOC_ITEM=@Item)
                  SELECT 0;
                ELSE BEGIN
                INSERT INTO dbo.DOCPRODUCTOS
                  (EMP_NIT,DOC_ANO,DOC_MES,CODDOC,DOC_NUMERO,BODEGASALIDA,DOC_ITEM,CODPROD,DESCRIPCION,CODMEDIDA,
                   CANTIDAD,EQUIVALE,CANTIDADINV,COSTO,PRECIO,TOTALCOSTO,SUBTOTALPROD,SUBTOTAL,PORDESCUFAC,DESCUENTOFAC,
                   TOTALDESCUENTO,TOTALPRECIO,DESCUENTOPROD,PORDESCUPROD,PRODPRECIO,TIPOCAMBIO,CODFAC,NUMFAC,ITEMFAC,
                   DOCPESO,NOAFECTAINV,FLETE,PRECIOFIN,TOTALPRECIOFIN,COSTOINV,TOTALCOSTOINV,CANTIDADBONI,CODINV,NUMINV,
                   ITEMINV,TIPOCLIE,LISTA,PORIVA,VALORIVA,VALORIMPU1,NOLOTE,NCUENTAMESA,COSTOINVDOL,TOTALCOSTOINVDOL,
                   IMPCOMBUSTIBLE,CODVENPROD,DESEMPAQUE,SOBREPRECIO,COMIVEN,CANTIDADORIGINAL,CANTIDADMODIFICADA,
                   PORTIMBREPRENSA,VALORTIMBREPRENSA,CODTIPODESCU,TOTALPUNTOS,CANTIDADPIEZAS,PRE_IDB,POR_IDB,VALOR_IDB,
                   COSTOINVBOD,TOTCOSINVBOD,CODPRODLEECODIGO,NSERIETARJETA,CODPROD_RECARGOTC,PRECIO_RECARGOTC,PRECIO_ORIGEN,PRECIOMINIMO_ORIGEN)
                VALUES
                  (@Empresa,@Anio,@Mes,@Tipo,@Numero,@Bodega,@Item,@Producto,@Descripcion,@Medida,
                   @Cantidad,@Equivalencia,@CantidadInventario,@Costo,@Precio,@TotalCosto,@SubtotalProducto,@Subtotal,@PorcentajeDescuentoDocumento,@DescuentoDocumento,
                   @DescuentoTotal,@Total,@DescuentoProducto,@PorcentajeDescuentoProducto,@PrecioBase,@TipoCambio,'','',0,
                   0,0,@Flete,@PrecioFin,@TotalPrecioFin,@CostoInventario,@TotalCostoInventario,0,'','',
                   0,@TipoPrecio,@Lista,@PorcentajeIva,@Iva,@Impuesto1,'SN','',@CostoInventarioDolares,@TotalCostoInventarioDolares,
                   @ImpuestoCombustible,0,'',0,0,0,0,
                   @PorcentajeTimbre,@Timbre,'',@Puntos,0,@PrecioIdb,@PorcentajeIdb,@ValorIdb,
                   @CostoBodega,@TotalCostoBodega,'','','',0,@PrecioOriginal,@PrecioMinimo);
                SELECT 1;
                END
                """, p, cancellationToken: ct)) == 1;
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        { throw new ReglaNegocioException("El ítem se ocupó durante el alta. Actualiza las líneas antes de volver a intentar; no se reintentó automáticamente."); }
    }
    public async Task ImpuestosAsync(Sesion s, string tipo, string numero, IReadOnlyList<LineaDocumento> lineas, CancellationToken ct)
    {
        if (lineas.Count == 0) return;
        // Una sola sentencia, igual que el UPDATE colectivo de BTNllenaprod; sin objetos nuevos de BD.
        var filas = JsonSerializer.Serialize(lineas.Select(l => new { l.Item, l.Impuesto1, l.Total }));
        await conexion.ExecuteAsync(new CommandDefinition("""
            UPDATE d SET VALORIMPU1=f.Impuesto1,TOTALPRECIO=f.Total FROM dbo.DOCPRODUCTOS d
            JOIN OPENJSON(@Filas) WITH (Item int '$.Item',Impuesto1 float '$.Impuesto1',Total float '$.Total') f ON f.Item=d.DOC_ITEM
            WHERE d.EMP_NIT=@Empresa AND d.CODDOC=@Tipo AND d.DOC_NUMERO=@Numero
            """, new { s.Empresa, Tipo = tipo, Numero = numero, Filas = filas }, cancellationToken: ct));
    }
    public async Task DescuentosAsync(Sesion s, string tipo, string numero, IReadOnlyList<LineaDocumento> lineas, CancellationToken ct)
    {
        // Única atomicidad añadida aquí es la que YA existe en ACTUALIZAdescuentoproductos.
        await using var tx = await conexion.BeginTransactionAsync(ct);
        foreach (var l in lineas)
            await conexion.ExecuteAsync(new CommandDefinition("""
                UPDATE dbo.DOCPRODUCTOS SET PORDESCUFAC=@PorcentajeDescuentoDocumento,DESCUENTOFAC=@DescuentoDocumento,
                  TOTALDESCUENTO=@DescuentoTotal,TOTALPRECIO=@Total,VALORIVA=@Iva,VALORIMPU1=@Impuesto1
                WHERE EMP_NIT=@Empresa AND CODDOC=@Tipo AND DOC_NUMERO=@Numero AND DOC_ITEM=@Item
                """, new { s.Empresa, Tipo = tipo, Numero = numero, l.Item, l.PorcentajeDescuentoDocumento, l.DescuentoDocumento, l.DescuentoTotal, l.Total, l.Iva, l.Impuesto1 }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
    }
    public async Task CabeceraPrimeraLineaAsync(Sesion s, string tipo, string numero, ContextoAltaLinea c, CancellationToken ct) =>
        await conexion.ExecuteAsync(new CommandDefinition("""
            UPDATE dbo.DOCUMENTOS SET DOC_FECHA=@Fecha,NITCLIE=@Cliente,DOC_NIT=@NitFactura,DOC_NOMREF=@NombreFactura,
              DOC_DOLARES=@Dolares,CODVEN=@Vendedor WHERE EMP_NIT=@Empresa AND CODDOC=@Tipo AND DOC_NUMERO=@Numero
            """, new { s.Empresa, Tipo = tipo, Numero = numero, Fecha = c.Fecha.Date, c.Cliente, c.NitFactura, c.NombreFactura, c.Dolares, c.Vendedor }, cancellationToken: ct));
    public ValueTask DisposeAsync() => conexion.DisposeAsync();

    // BUSCA_PrecioProducto: por producto/medida; no vuelve a exigir VENTAMEDIDA
    // ni los filtros del selector de alta para una medida ya grabada.
    public Task<MedidaAlta?> MedidaModificacionAsync(Sesion s, string producto, string medida, CancellationToken ct) =>
        conexion.QuerySingleOrDefaultAsync<MedidaAlta>(new CommandDefinition("""
            SELECT CODMEDIDA Codigo,EQUIVALE Equivalencia,COSTO Costo,PRECIO Publico,
              ESCALA Escala,OFERTA Oferta,ESPECIAL Especial,MAYORISTA Mayorista
            FROM dbo.PRECIOS WHERE EMP_NIT=@Empresa AND CODPROD=@Producto AND CODMEDIDA=@Medida
            """, new { s.Empresa, Producto = producto, Medida = medida }, cancellationToken: ct));

    // BTNabcejecutar_Click (original 5768-5794). Texto fijo, todos los valores
    // parametrizados. Mantiene las omisiones de puntos/costos auxiliares del VB6.
    public Task<int> ActualizarImportesAsync(Sesion s, string tipo, string numero, LineaDocumento l, CancellationToken ct)
    {
        var p = new DynamicParameters(l);
        p.Add("Empresa", s.Empresa); p.Add("Tipo", tipo); p.Add("Numero", numero);
        return conexion.ExecuteAsync(new CommandDefinition("""
            UPDATE dbo.DOCPRODUCTOS SET CANTIDAD=@Cantidad,VALOR_IDB=@ValorIdb,
              CANTIDADINV=@CantidadInventario,EQUIVALE=@Equivalencia,SUBTOTAL=@Subtotal,
              DESCUENTOPROD=@DescuentoProducto,PORDESCUPROD=@PorcentajeDescuentoProducto,
              SUBTOTALPROD=@SubtotalProducto,DESCUENTOFAC=@DescuentoDocumento,
              PORDESCUFAC=@PorcentajeDescuentoDocumento,TOTALDESCUENTO=@DescuentoTotal,
              COSTO=@Costo,PRECIO=@Precio,TOTALCOSTO=@TotalCosto,PRODPRECIO=@PrecioBase,
              TIPOCAMBIO=@TipoCambio,PORIVA=@PorcentajeIva,VALORIVA=@Iva,VALORIMPU1=@Impuesto1,
              TIPOCLIE=@TipoPrecio,LISTA=@Lista,TOTALPRECIO=@Total
            WHERE EMP_NIT=@Empresa AND CODDOC=@Tipo AND DOC_NUMERO=@Numero AND DOC_ITEM=@Item
            """, p, cancellationToken: ct));
    }

    // Segundo guardado separado, igual que rs.Update de la descripción.
    // DESEMPAQUE solo se modifica en el cálculo especial 014, fuera del SPEC.
    public Task<int> ActualizarDescripcionAsync(Sesion s, string tipo, string numero, int item, string descripcion, CancellationToken ct) =>
        conexion.ExecuteAsync(new CommandDefinition("""
            UPDATE dbo.DOCPRODUCTOS SET DESCRIPCION=@Descripcion
            WHERE EMP_NIT=@Empresa AND CODDOC=@Tipo AND DOC_NUMERO=@Numero AND DOC_ITEM=@Item
            """, new { s.Empresa, Tipo = tipo, Numero = numero, Item = item, Descripcion = descripcion }, cancellationToken: ct));
}
