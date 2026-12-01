using Locora.SharedKernel.Abstractions.Time;

namespace Locora.SharedKernel.Time;

public sealed class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
