using System.Globalization;
using Proformas.Application;

namespace Proformas.Api;

public sealed class FiltroSesion : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var headers = context.HttpContext.Request.Headers;
        if (headers["X-Empresa"].Count != 1 || string.IsNullOrWhiteSpace(headers["X-Empresa"]) ||
            headers["X-Usuario"].Count != 1 || string.IsNullOrWhiteSpace(headers["X-Usuario"]) ||
            headers["X-Anio"].Count != 1 || !int.TryParse(headers["X-Anio"], NumberStyles.None, CultureInfo.InvariantCulture, out var anio) || anio is < 1 or > 9999 ||
            headers["X-Mes"].Count != 1 || !int.TryParse(headers["X-Mes"], NumberStyles.None, CultureInfo.InvariantCulture, out var mes) || mes is < 1 or > 12)
        {
            return Results.Problem(statusCode: 400, title: "Contexto de sesión inválido", detail: "Envíe X-Empresa, X-Usuario, X-Anio y X-Mes válidos.");
        }
        var idSesion = headers["X-Sesion"].ToString();
        if (headers["X-Sesion"].Count > 1 || (idSesion.Length > 0 && !Guid.TryParse(idSesion, out _)))
            return Results.Problem(statusCode: 400, title: "Contexto de sesión inválido", detail: "X-Sesion debe ser un identificador válido.");
        context.HttpContext.Items[typeof(Sesion)] = new Sesion(headers["X-Empresa"].ToString().Trim(), headers["X-Usuario"].ToString().Trim(), anio, mes, idSesion.Length == 0 ? null : idSesion);
        return await next(context);
    }
}
