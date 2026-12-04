using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;
using Proformas.Application;

namespace Proformas.Infrastructure;

public sealed class DocumentosRepository(ConexionSql conexiones) : IDocumentosRepository
{
    public async Task<IReadOnlyList<TipoDocumento>> ListarTiposAsync(Sesion sesion, CancellationToken ct)
    {
        const string sql = """
            SELECT CODDOC AS Codigo, DESDOC AS Descripcion, CORRELATIVO AS Correlativo, PRIMERO AS Primero
            FROM dbo.TIPODOCUMENTOS WHERE EMP_NIT = @Empresa AND TIPODOC = 'COT' AND TD_NOHABILITADO = 0
            ORDER BY CODDOC
            """;
        await using var conexion = conexiones.Crear();
        return (await conexion.QueryAsync<TipoDocumento>(new CommandDefinition(sql, sesion, cancellationToken: ct))).AsList();
    }

    public async Task<IReadOnlyList<ResumenProforma>> ListarAsync(Sesion sesion, CancellationToken ct)
    {
        const string sql = """
            SELECT d.CODDOC AS Tipo, LTRIM(d.DOC_NUMERO) AS Numero, d.DOC_FECHA AS Fecha,
                   d.DOC_NOMREF AS Cliente, d.DOC_TOTALVENTA AS Total, d.DOC_ESTATUS AS Estatus
            FROM dbo.DOCUMENTOS d JOIN dbo.TIPODOCUMENTOS t ON t.EMP_NIT=d.EMP_NIT AND t.CODDOC=d.CODDOC
            WHERE d.EMP_NIT=@Empresa AND d.DOC_ANO=@Anio AND d.DOC_MES=@Mes AND t.TIPODOC='COT'
            ORDER BY d.DOC_FECHA DESC, d.CODDOC, d.DOC_NUMERO
            """;
        await using var conexion = conexiones.Crear();
        return (await conexion.QueryAsync<ResumenProforma>(new CommandDefinition(sql, sesion, cancellationToken: ct))).AsList();
    }

    public async Task<ICreacionDocumento> IniciarCreacionAsync(CancellationToken ct)
    {
        var conexion = conexiones.Crear();
        try
        {
            await conexion.OpenAsync(ct);
            return new CreacionDocumentoSql(conexion);
        }
        catch
        {
            await conexion.DisposeAsync();
            throw;
        }
    }

    public async Task<int> LiberarAsync(Sesion sesion, string tipo, string numero, string identidad, CancellationToken ct)
    {
        await using var conexion = conexiones.Crear();
        return await conexion.ExecuteAsync(new CommandDefinition("""
            UPDATE dbo.DOCUMENTOS SET USUARIOENUSO = ''
            WHERE EMP_NIT=@Empresa AND CODDOC=@Tipo AND DOC_NUMERO=@Numero AND USUARIOENUSO=@Identidad
            """, new { sesion.Empresa, Tipo = tipo, Numero = numero, Identidad = identidad }, cancellationToken: ct));
    }
}

internal sealed class CreacionDocumentoSql(SqlConnection conexion) : ICreacionDocumento
{
    public Task<TipoCreacion?> ObtenerTipoAsync(string empresa, string tipo, CancellationToken ct) =>
        conexion.QuerySingleOrDefaultAsync<TipoCreacion>(new CommandDefinition("""
            SELECT TIPODOC AS TipoDoc, TIPOTRAN AS TipoTran, TIPOCORRE AS TipoCorre, CORRELATIVO AS Correlativo,
                   VERIFICACORRELATIVO AS VerificaCorrelativo, BODEGASALIDA AS BodegaSalida, TD_CONCRE AS Condicion
            FROM dbo.TIPODOCUMENTOS WHERE EMP_NIT=@Empresa AND CODDOC=@Tipo
            """, new { Empresa = empresa, Tipo = tipo }, cancellationToken: ct));

    public async Task<bool> ExisteDocumentoAsync(string empresa, string tipo, string numero, CancellationToken ct) =>
        await conexion.ExecuteScalarAsync<int>(new CommandDefinition("SELECT COUNT(*) FROM dbo.DOCUMENTOS WHERE EMP_NIT=@Empresa AND CODDOC=@Tipo AND DOC_NUMERO=@Numero", new { Empresa = empresa, Tipo = tipo, Numero = numero }, cancellationToken: ct)) > 0;

    public async Task<bool> ExisteCierreAsync(Sesion sesion, CancellationToken ct) =>
        await conexion.ExecuteScalarAsync<int>(new CommandDefinition("SELECT COUNT(*) FROM dbo.CIERRES WHERE EMP_NIT=@Empresa AND CIERRE_ANO=@Anio AND CIERRE_MES=@Mes", sesion, cancellationToken: ct)) > 0;

    public Task<double?> ObtenerTipoCambioAsync(string empresa, CancellationToken ct) =>
        conexion.QuerySingleOrDefaultAsync<double?>(new CommandDefinition("SELECT PAR_TIPOCAMBIO FROM dbo.EMPRESAS WHERE EMP_NIT=@Empresa", new { Empresa = empresa }, cancellationToken: ct));

    public Task InsertarAsync(DatosNuevaProforma documento, CancellationToken ct) =>
        conexion.ExecuteAsync(new CommandDefinition("""
            INSERT INTO dbo.DOCUMENTOS (EMP_NIT,DOC_MES,DOC_ANO,CODDOC,DOC_NUMERO,DOC_FECHA,DOC_FVENCE,DOC_HORA,BODEGASALIDA,DOC_ESTATUS,DOC_TIPOCAMBIO,USUARIO,USUARIOENUSO,DOC_CONTADOCREDITO)
            VALUES (@Empresa,@Mes,@Anio,@Tipo,@Numero,@Fecha,@Fecha,@Hora,@Bodega,'O',@Cambio,@Usuario,@Identidad,@Condicion)
            """, new { documento.Sesion.Empresa, documento.Sesion.Mes, documento.Sesion.Anio, documento.Tipo, documento.Numero, documento.Fecha, documento.Hora, documento.Bodega, documento.Cambio, documento.Sesion.Usuario, documento.Identidad, documento.Condicion }, cancellationToken: ct));

    public async Task<bool> IncrementarCorrelativoAsync(string empresa, string tipo, double numero, string origen, CancellationToken ct)
    {
        try
        {
            await using var tx = await conexion.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
            await conexion.ExecuteAsync(new CommandDefinition("UPDATE dbo.TIPODOCUMENTOS SET CORRELATIVO=CORRELATIVO+1, ISC_ORIGEN=@Origen WHERE EMP_NIT=@Empresa AND CODDOC=@Tipo AND CORRELATIVO=@Numero", new { Empresa = empresa, Tipo = tipo, Numero = numero, Origen = origen }, tx, cancellationToken: ct));
            await tx.CommitAsync(ct);
            return true;
        }
        catch (SqlException)
        {
            // La función VB6 maneja el error y devuelve False; el llamador ignora ese resultado.
            return false;
        }
    }

    public async ValueTask DisposeAsync()
    {
        await conexion.DisposeAsync();
    }
}
