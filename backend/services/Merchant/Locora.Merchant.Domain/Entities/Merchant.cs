using Locora.Merchant.Domain.Enums;
using Locora.Merchant.Domain.Events;
using Locora.SharedKernel.Abstractions.Time;
using Locora.SharedKernel.Exceptions;

namespace Locora.Merchant.Domain.Entities;

public sealed class Merchant : Locora.SharedKernel.Domain.AggregateRoot
{
    private Merchant()
    {
    }

    private Merchant(
        Guid id,
        string ownerId,
        string name,
        string description,
        MerchantType merchantType,
        string email,
        string phoneNumber,
        DateTimeOffset now)
    {
        Id = id;
        OwnerId = ownerId;
        Name = name;
        Description = description;
        MerchantType = merchantType;
        Email = email;
        PhoneNumber = phoneNumber;
        Status = MerchantStatus.Pending;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public Guid Id { get; private set; }

    public string OwnerId { get; private set; } = string.Empty;

    public string Name { get; private set; } = string.Empty;

    public string Description { get; private set; } = string.Empty;

    public MerchantType MerchantType { get; private set; }

    public string Email { get; private set; } = string.Empty;

    public string PhoneNumber { get; private set; } = string.Empty;

    /// <summary>Optional storefront cover image.</summary>
    public string? ImageUrl { get; private set; }

    public MerchantStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public bool IsActive => Status == MerchantStatus.Active;

    public static Merchant Create(
        string ownerId,
        string name,
        string description,
        MerchantType merchantType,
        string email,
        string phoneNumber,
        IDateTimeProvider timeProvider)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ownerId);
        ArgumentNullException.ThrowIfNull(description);
        ArgumentNullException.ThrowIfNull(email);
        ArgumentNullException.ThrowIfNull(phoneNumber);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ValidateName(name);

        var merchant = !Enum.IsDefined(merchantType)
            ? throw new DomainException("merchant.invalid_type", "A valid merchant type is required.")
            : new Merchant(
            Guid.NewGuid(),
            ownerId,
            name.Trim(),
            description?.Trim() ?? string.Empty,
            merchantType,
            email.Trim(),
            phoneNumber.Trim(),
            timeProvider.UtcNow);

        merchant.Raise(new MerchantCreatedDomainEvent(
            merchant.Id, merchant.OwnerId, merchant.Name, (int)merchant.MerchantType, merchant.CreatedAt));

        return merchant;
    }

    public void Update(
        string name,
        string description,
        MerchantType merchantType,
        string email,
        string phoneNumber,
        IDateTimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(description);
        ArgumentNullException.ThrowIfNull(email);
        ArgumentNullException.ThrowIfNull(phoneNumber);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ValidateName(name);

        if (!Enum.IsDefined(merchantType))
        {
            throw new DomainException("merchant.invalid_type", "A valid merchant type is required.");
        }

        Name = name.Trim();
        Description = description?.Trim() ?? string.Empty;
        MerchantType = merchantType;
        Email = email.Trim();
        PhoneNumber = phoneNumber.Trim();
        UpdatedAt = timeProvider.UtcNow;
    }

    public void Activate(IDateTimeProvider timeProvider)
    {
        if (Status == MerchantStatus.Active)
        {
            return;
        }

        Status = MerchantStatus.Active;
        UpdatedAt = timeProvider.UtcNow;

        Raise(new MerchantStatusChangedDomainEvent(Id, OwnerId, (int)Status, UpdatedAt));
    }

    public void Suspend(IDateTimeProvider timeProvider)
    {
        if (Status == MerchantStatus.Suspended)
        {
            return;
        }

        Status = MerchantStatus.Suspended;
        UpdatedAt = timeProvider.UtcNow;

        Raise(new MerchantStatusChangedDomainEvent(Id, OwnerId, (int)Status, UpdatedAt));
    }

    /// <summary>Sets the storefront cover. Kept out of Create so the API contract stays stable.</summary>
    public void SetImageUrl(string? imageUrl)
    {
        ImageUrl = string.IsNullOrWhiteSpace(imageUrl) ? null : imageUrl.Trim();
    }

    public void EnsureOwnedBy(string? userId)
    {
        if (string.IsNullOrWhiteSpace(userId) || !string.Equals(OwnerId, userId, StringComparison.Ordinal))
        {
            throw new ForbiddenException("Only the merchant owner can perform this operation.");
        }
    }

    public void EnsureCanCreateStore()
    {
        if (Status == MerchantStatus.Suspended)
        {
            throw new DomainException(
                "merchant.suspended",
                "A suspended merchant cannot create new stores.");
        }
    }

    private static void ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("merchant.name_required", "Merchant name is required.");
        }
    }
}
