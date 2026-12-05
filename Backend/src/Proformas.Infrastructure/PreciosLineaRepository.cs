using Dapper;
using Proformas.Application;

namespace Proformas.Infrastructure;

public sealed class PreciosLineaRepository(ConexionSql conexiones) : IPreciosLineaRepository
{
    public async Task<PrecioMedidaDatos?> BuscarAsync(Sesion sesion, string producto, string medida, string? bodega, CancellationToken ct)
    {
        await using var conexion = conexiones.Crear();
        return await conexion.QuerySingleOrDefaultAsync<PrecioMedidaDatos>(new CommandDefinition("""
            SELECT p.CODPROD Producto,p.DESPROD Descripcion,m.CODMEDIDA Medida,
                m.EQUIVALE Equivalencia,m.COSTO Costo,m.PRECIO Publico,m.ESCALA Escala,
                m.OFERTA Oferta,m.ESPECIAL Especial,m.MAYORISTA Mayorista,p.ESCALA UmbralEscala,
                p.FECHAINIOFERTA InicioOferta,p.FECHAFINOFERTA FinOferta,m.GRUPORANGO GrupoRango
            FROM dbo.PRODUCTOS p JOIN dbo.PRECIOS m ON m.EMP_NIT=p.EMP_NIT AND m.CODPROD=p.CODPROD
            WHERE p.EMP_NIT=@Empresa AND p.CODPROD=@Producto AND m.CODMEDIDA=@Medida
              AND (m.VENTAMEDIDA=1) AND p.NOHABILITADO=0
              AND NOT EXISTS (SELECT 1 FROM dbo.MEDIDANOHABILITADA n
                  WHERE n.EMP_NIT=p.EMP_NIT AND n.CODPROD=p.CODPROD AND n.CODBODEGA=@Bodega AND n.CODMEDIDA=m.CODMEDIDA)
            """, new { sesion.Empresa, Producto = producto, Medida = medida, Bodega = bodega }, cancellationToken: ct));
    }
}
