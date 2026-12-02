using Locora.SharedKernel.Results;

namespace Locora.SharedKernel.Exceptions;

/// <summary>
/// Raised when the current identity is not allowed to perform an operation.
/// </summary>
public sealed class ForbiddenException(string message)
    : ApplicationExceptionBase(Error.Forbidden("forbidden", message));

/// <summary>
/// Raised when a requested aggregate does not exist.
/// </summary>
public sealed class NotFoundException(string code, string message)
    : ApplicationExceptionBase(Error.NotFound(code, message));
