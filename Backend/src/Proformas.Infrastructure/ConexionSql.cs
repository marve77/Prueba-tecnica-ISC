using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace Proformas.Infrastructure;

public sealed class ConexionSql(IConfiguration configuration)
{
    public SqlConnection Crear() => new(configuration.GetConnectionString("Default")
        ?? throw new InvalidOperationException("La conexión a la base de datos no está configurada."));
}
