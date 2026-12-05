namespace Proformas.Application;

public sealed class ReglaNegocioException(string message) : Exception(message);
public sealed class RecursoNoEncontradoException(string message) : Exception(message);
public sealed class DocumentoSoloLecturaException(string message) : Exception(message);
public sealed class ConfirmacionFechaException(string message) : Exception(message);
public sealed class ConfirmacionCostoException(string message) : Exception(message);
public sealed class AltaParcialException(string message, Exception inner) : Exception(message, inner);
public sealed class ModificacionParcialException(string message, Exception inner) : Exception(message, inner);
