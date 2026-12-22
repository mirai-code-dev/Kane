namespace Kane.Service.Exceptions;

/// <summary>Base das exceptions com status HTTP 1:1. O host traduz <see cref="StatusCode"/> em ProblemDetails; o núcleo não conhece ASP.NET.</summary>
public abstract class AppException(string message, int statusCode, Exception? inner = null) : Exception(message, inner)
{
    public int StatusCode { get; } = statusCode;
}
