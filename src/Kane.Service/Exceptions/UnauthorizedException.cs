namespace Kane.Service.Exceptions;

public sealed class UnauthorizedException(string message, Exception? inner = null) : AppException(message, 401, inner);
