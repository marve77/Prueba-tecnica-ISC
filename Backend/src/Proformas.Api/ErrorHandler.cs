using Microsoft.AspNetCore.Diagnostics;
using Proformas.Application;

namespace Proformas.Api;

public sealed class ErrorHandler(ILogger<ErrorHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title, detail) = exception switch
        {
            ConfirmacionFechaException => (400, "Confirmación de fecha", exception.Message),
            ConfirmacionCostoException => (400, "Confirmación de costo", exception.Message),
            AltaParcialException => (500, "Línea guardada; recálculo pendiente", exception.Message),
            ModificacionParcialException => (500, "Modificación parcial de línea", exception.Message),
            ReglaNegocioException => (400, "Regla de negocio", exception.Message),
            RecursoNoEncontradoException => (404, "Recurso no encontrado", exception.Message),
            DocumentoSoloLecturaException => (409, "Documento de solo lectura", exception.Message),
            _ => (500, "Error interno", "No fue posible completar la solicitud.")
        };
        if (status == 500) logger.LogError(exception, "Error no controlado al procesar la solicitud");
        await Results.Problem(statusCode: status, title: title, detail: detail).ExecuteAsync(context);
        return true;
    }
}
