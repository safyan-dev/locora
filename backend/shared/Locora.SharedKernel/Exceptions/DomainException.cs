using Locora.SharedKernel.Results;

namespace Locora.SharedKernel.Exceptions;

/// <summary>
/// Raised when a domain invariant or a business rule is violated.
/// </summary>
public sealed class DomainException : ApplicationExceptionBase
{
    public DomainException(string code, string message)
        : base(new Error(code, message, ErrorType.Failure))
    {
    }

    public DomainException(Error error)
        : base(error)
    {
    }
}
