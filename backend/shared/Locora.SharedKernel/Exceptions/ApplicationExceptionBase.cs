using Locora.SharedKernel.Results;

namespace Locora.SharedKernel.Exceptions;

public abstract class ApplicationExceptionBase : Exception
{
    protected ApplicationExceptionBase(Error error)
        : base(GetMessage(error))
    {
        Error = error;
    }

    protected ApplicationExceptionBase(Error error, Exception innerException)
        : base(GetMessage(error), innerException)
    {
        Error = error;
    }

    public Error Error { get; }

    private static string GetMessage(Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return error.Message;
    }
}
