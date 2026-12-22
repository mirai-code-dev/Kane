namespace Kane.Service.Exceptions;

public sealed class NotFoundException(string message, Exception? inner = null) : AppException(message, 404, inner);
