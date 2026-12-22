namespace Kane.Service.Exceptions;

public sealed class ForbiddenException(string message, Exception? inner = null) : AppException(message, 403, inner);
