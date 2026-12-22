namespace Kane.Service.Exceptions;

/// <summary>400 com os erros agrupados por campo.</summary>
public sealed class ValidationErrorsException(IReadOnlyDictionary<string, string[]> errors)
    : AppException("Um ou mais campos são inválidos.", 400)
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;
}
