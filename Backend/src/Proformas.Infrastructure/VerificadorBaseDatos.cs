using Dapper;

namespace Proformas.Infrastructure;

public sealed class VerificadorBaseDatos(ConexionSql conexiones)
{
    public async Task VerificarAsync(CancellationToken cancellationToken)
    {
        await using var conexion = conexiones.Crear();
        await conexion.OpenAsync(cancellationToken);
        await conexion.ExecuteScalarAsync<int>(new CommandDefinition("SELECT 1", cancellationToken: cancellationToken));
    }
}
