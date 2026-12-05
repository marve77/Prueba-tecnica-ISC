using System.Data;
using System.Data.Common;
using Dapper;
using Microsoft.Data.SqlClient;
using Proformas.Application;
using Proformas.Domain;
using System.Text.Json;

namespace Proformas.Infrastructure;

public sealed class CabeceraRepository(ConexionSql conexiones) : ICabeceraRepository
{
    public async Task<ICabeceraTransaccion> IniciarAsync(CancellationToken ct)
    {
        var conexion = conexiones.Crear();
        try
        {
            await conexion.OpenAsync(ct);
            return new CabeceraSql(conexion, await conexion.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct));
        }
        catch { await conexion.DisposeAsync(); throw; }
    }
}

internal sealed class CabeceraSql(SqlConnection conexion, DbTransaction tx) : ICabeceraTransaccion
{
    public Task<TipoApertura?> ObtenerTipoAsync(Sesion sesion, string tipo, CancellationToken ct) =>
        conexion.QuerySingleOrDefaultAsync<TipoApertura>(new CommandDefinition("SELECT TIPODOC TipoDoc,TIPOTRAN TipoTran FROM dbo.TIPODOCUMENTOS WHERE EMP_NIT=@Empresa AND CODDOC=@Tipo", new { sesion.Empresa, Tipo = tipo }, tx, cancellationToken: ct));
    public Task<Cabecera?> BuscarAsync(Sesion sesion, string tipo, string numero, CancellationToken ct) =>
        conexion.QuerySingleOrDefaultAsync<Cabecera>(new CommandDefinition("""
            SELECT d.CODDOC Tipo,d.DOC_NUMERO Numero,d.DOC_ANO Anio,d.DOC_MES Mes,d.DOC_ESTATUS Estatus,
              d.USUARIOENUSO UsuarioEnUso,d.DOC_FECHA Fecha,d.DOC_FVENCE Vencimiento,d.NITCLIE Cliente,
              d.DOC_NIT NitFactura,d.DOC_NOMREF NombreFactura,d.BODEGASALIDA Bodega,d.CODVEN Vendedor,
              d.DOC_DIASCREDITO DiasCredito,d.DOC_CONTADOCREDITO Condicion,d.DOC_TIPOCAMBIO TipoCambio,
               d.DOC_IMPUESTO1 Impuesto1,d.DOC_TOTALVENTA Total,d.DOC_DIRENTREGA DireccionEntrega,d.DOC_OBS Observaciones,
               d.DOC_DOLARES Dolares,d.DOC_PORDESCUFAC PorcentajeDescuentoDocumento
            FROM dbo.DOCUMENTOS d
            JOIN dbo.TIPODOCUMENTOS t ON t.EMP_NIT=d.EMP_NIT AND t.CODDOC=d.CODDOC AND t.TIPODOC='COT'
            WHERE d.EMP_NIT=@Empresa AND d.CODDOC=@Tipo AND d.DOC_NUMERO=@Numero
            """, new { sesion.Empresa, Tipo = tipo, Numero = numero }, tx, cancellationToken: ct));
    public async Task<bool> CierreAsync(Sesion sesion, CancellationToken ct) => await conexion.ExecuteScalarAsync<int>(new CommandDefinition("SELECT COUNT(*) FROM dbo.CIERRES WHERE EMP_NIT=@Empresa AND CIERRE_ANO=@Anio AND CIERRE_MES=@Mes", sesion, tx, cancellationToken: ct)) > 0;
    public async Task<IReadOnlyList<LineaConsulta>> LineasAsync(Sesion sesion, string tipo, string numero, CancellationToken ct) => (await conexion.QueryAsync<LineaConsulta>(new CommandDefinition("SELECT DOC_ITEM Item,CODPROD Producto,DESCRIPCION Descripcion,CODMEDIDA Medida,CANTIDAD Cantidad,PRECIO Precio,TOTALPRECIO Total FROM dbo.DOCPRODUCTOS WHERE EMP_NIT=@Empresa AND CODDOC=@Tipo AND DOC_NUMERO=@Numero ORDER BY DOC_ITEM", new { sesion.Empresa, Tipo = tipo, Numero = numero }, tx, cancellationToken: ct))).AsList();
    public async Task<IReadOnlyList<FilaImpuestoDocumento>> LeerImpuestosAsync(Sesion sesion, string tipo, string numero, CancellationToken ct) =>
        (await conexion.QueryAsync<FilaImpuestoDocumento>(new CommandDefinition("""
            SELECT DOC_ITEM Item,SUBTOTALPROD SubtotalProducto,DESCUENTOFAC DescuentoFactura,
              SUBTOTAL Subtotal,TOTALDESCUENTO DescuentoTotal,VALORIVA Iva
            FROM dbo.DOCPRODUCTOS WITH (UPDLOCK)
            WHERE EMP_NIT=@Empresa AND CODDOC=@Tipo AND DOC_NUMERO=@Numero ORDER BY DOC_ITEM
            """, new { sesion.Empresa, Tipo = tipo, Numero = numero }, tx, cancellationToken: ct))).AsList();

    public async Task GuardarImpuestosAsync(Sesion sesion, string tipo, string numero, IReadOnlyList<ImpuestoDocumentoCalculado> filas, CancellationToken ct)
    {
        if (filas.Count == 0) return;
        // Lectura con UPDLOCK dentro de la transacción existente: al mover el cálculo
        // fuera de SQL no se permite sobrescribir esas filas con una lectura obsoleta.
        // Se conserva un UPDATE colectivo, sin fórmulas ni objetos nuevos de BD.
        await conexion.ExecuteAsync(new CommandDefinition("""
            UPDATE d SET VALORIMPU1=f.Impuesto,TOTALPRECIO=f.Total
            FROM dbo.DOCPRODUCTOS d
            JOIN OPENJSON(@Filas) WITH (Item int '$.Item',Impuesto float '$.Impuesto',Total float '$.Total') f ON f.Item=d.DOC_ITEM
            WHERE d.EMP_NIT=@Empresa AND d.CODDOC=@Tipo AND d.DOC_NUMERO=@Numero
            """, new { sesion.Empresa, Tipo = tipo, Numero = numero, Filas = JsonSerializer.Serialize(filas) }, tx, cancellationToken: ct));
    }
    public Task<ClienteDatos?> ClienteAsync(Sesion sesion, string cliente, CancellationToken ct) => conexion.QuerySingleOrDefaultAsync<ClienteDatos>(new CommandDefinition("""
        SELECT NITCLIE Codigo,NOMCLIE Nombre,NITFACTURA NitFactura,NOMFAC NombreFactura,DIRCLIE Direccion,CODVEN Vendedor,DIASCREDITO DiasCredito,IMPUESTO1 Impuesto1,TIPOCLIE TipoPrecio,LISTA Lista,CODTIPOCLIE Categoria
        FROM dbo.CLIENTES WHERE EMP_NIT=@Empresa AND NITCLIE=@Cliente
        """, new { sesion.Empresa, Cliente = cliente }, tx, cancellationToken: ct));
    public Task<int> SeleccionarClienteAsync(Sesion sesion, string tipo, string numero, string cliente, CancellationToken ct) => conexion.ExecuteAsync(new CommandDefinition("""
        UPDATE dbo.DOCUMENTOS SET NITCLIE=@Cliente WHERE EMP_NIT=@Empresa AND CODDOC=@Tipo AND DOC_NUMERO=@Numero
        """, new { sesion.Empresa, Tipo = tipo, Numero = numero, Cliente = cliente }, tx, cancellationToken: ct));
    public async Task<bool> VendedorAsync(Sesion sesion, int vendedor, CancellationToken ct) => await conexion.ExecuteScalarAsync<int>(new CommandDefinition("SELECT COUNT(*) FROM dbo.VENDEDORES WHERE EMP_NIT=@Empresa AND CODVEN=@Vendedor", new { sesion.Empresa, Vendedor = vendedor }, tx, cancellationToken: ct)) > 0;
    public Task<string?> NombreVendedorAsync(Sesion sesion, int vendedor, CancellationToken ct) => conexion.QuerySingleOrDefaultAsync<string>(new CommandDefinition("SELECT NOMVEN FROM dbo.VENDEDORES WHERE EMP_NIT=@Empresa AND CODVEN=@Vendedor", new { sesion.Empresa, Vendedor = vendedor }, tx, cancellationToken: ct));
    public async Task<bool> BodegaAsync(Sesion sesion, string bodega, CancellationToken ct) => await conexion.ExecuteScalarAsync<int>(new CommandDefinition("SELECT COUNT(*) FROM dbo.BODEGAS WHERE EMP_NIT=@Empresa AND CODBODEGA=@Bodega COLLATE SQL_Latin1_General_CP1_CS_AS", new { sesion.Empresa, Bodega = bodega }, tx, cancellationToken: ct)) > 0;
    public Task<int> TomarAsync(Sesion sesion, string tipo, string numero, string identidad, CancellationToken ct) => conexion.ExecuteAsync(new CommandDefinition("""
        UPDATE dbo.DOCUMENTOS SET USUARIOENUSO=@Identidad
        WHERE EMP_NIT=@Empresa AND CODDOC=@Tipo AND DOC_NUMERO=@Numero
        """, new { sesion.Empresa, Tipo = tipo, Numero = numero, Identidad = identidad }, tx, cancellationToken: ct));
    public Task<int> ActualizarAsync(Sesion sesion, string tipo, string numero, string identidad, CabeceraSolicitud datos, ClienteDatos cliente, int dias, DateTime? vencimiento, double impuesto, CancellationToken ct) => conexion.ExecuteAsync(new CommandDefinition("""
        UPDATE dbo.DOCUMENTOS SET NITCLIE=@Cliente,DOC_NIT=@NitFactura,DOC_NOMREF=@NombreFactura,
          BODEGASALIDA=@Bodega,CODVEN=@Vendedor,DOC_FECHA=@Fecha,DOC_FVENCE=@Vencimiento,
          DOC_DIASCREDITO=@Dias,DOC_CONTADOCREDITO=@Condicion,DOC_TIPOCAMBIO=@TipoCambio,
          DOC_IMPUESTO1=@Impuesto1,DOC_DIRENTREGA=@DireccionEntrega,DOC_OBS=@Observaciones
        WHERE EMP_NIT=@Empresa AND CODDOC=@Tipo AND DOC_NUMERO=@Numero
        """, new { sesion.Empresa, Tipo = tipo, Numero = numero, Identidad = identidad, Cliente = cliente.Codigo, datos.NitFactura, datos.NombreFactura, Bodega = datos.Bodega?.Trim() ?? "", datos.Vendedor, Fecha = datos.Fecha.Date, Vencimiento = vencimiento, Dias = dias, datos.Condicion, datos.TipoCambio, Impuesto1 = impuesto, datos.DireccionEntrega, datos.Observaciones }, tx, cancellationToken: ct));
    public Task ConfirmarAsync(CancellationToken ct) => tx.CommitAsync(ct);
    public async ValueTask DisposeAsync() { await tx.DisposeAsync(); await conexion.DisposeAsync(); }
}
