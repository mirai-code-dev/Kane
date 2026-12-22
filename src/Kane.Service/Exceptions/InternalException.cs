namespace Kane.Service.Exceptions;

public sealed class InternalException(string message, Exception? inner = null) : AppException(message, 500, inner);
