namespace Kane.Service.Exceptions;

public sealed class BadRequestException(string message, Exception? inner = null) : AppException(message, 400, inner);
