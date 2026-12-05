using Microsoft.Extensions.Options;
using Proformas.Application;

namespace Proformas.Api;

public sealed class PermisosEscenario(IOptions<EscenarioOptions> escenario) : IPermisos
{
    public bool PermiteAcceso(int permiso) => escenario.Value.Permisos.Activos.Contains(permiso);
}
