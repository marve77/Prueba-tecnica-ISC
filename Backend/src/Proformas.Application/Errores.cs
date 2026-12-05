namespace Proformas.Application;

public sealed class ReglaNegocioException(string message) : Exception(message);
public sealed class RecursoNoEncontradoException(string message) : Exception(message);
public sealed class DocumentoSoloLecturaException(string message) : Exception(message);
public sealed class ConfirmacionFechaException(string message) : Exception(message);
