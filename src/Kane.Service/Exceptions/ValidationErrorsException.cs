namespace Kane.Service.Exceptions;

public sealed class ValidationErrorsException(IReadOnlyDictionary<string, string[]> errors)
    : AppException("Um ou mais campos são inválidos.", 400)
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;
}
