namespace Kane.Service.Exceptions;

public sealed class ConflictException(string message, Exception? inner = null) : AppException(message, 409, inner);
