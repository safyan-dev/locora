using Locora.SharedKernel.Abstractions.Time;
using Locora.SharedKernel.Exceptions;

namespace Locora.Delivery.Domain.Entities;

public sealed class Courier
{
    private Courier()
    {
    }

    private Courier(Guid id, Guid userId, string name, string phoneNumber, DateTimeOffset now)
    {
        Id = id;
        UserId = userId;
        Name = name;
        PhoneNumber = phoneNumber;
        IsAvailable = true;
        CreatedAt = now;
    }

    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string PhoneNumber { get; private set; } = string.Empty;

    public bool IsAvailable { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static Courier Register(
        Guid userId,
        string name,
        string phoneNumber,
        IDateTimeProvider timeProvider) => userId == Guid.Empty
            ? throw new DomainException("courier.user_required", "A courier must be linked to a user.")
            : string.IsNullOrWhiteSpace(name)
            ? throw new DomainException("courier.name_required", "Courier name is required.")
            : new Courier(Guid.NewGuid(), userId, name.Trim(), phoneNumber.Trim(), timeProvider.UtcNow);

    public void SetAvailability(bool isAvailable) => IsAvailable = isAvailable;

    public void UpdateProfile(string name, string phoneNumber)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("courier.name_required", "Courier name is required.");
        }

        if (string.IsNullOrWhiteSpace(phoneNumber))
        {
            throw new DomainException("courier.phone_required", "Courier phone number is required.");
        }

        Name = name.Trim();
        PhoneNumber = phoneNumber.Trim();
    }

    public void EnsureOwnedBy(Guid userId)
    {
        if (UserId != userId)
        {
            throw new ForbiddenException("Only this courier can perform this operation.");
        }
    }
}
