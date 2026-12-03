using Locora.SharedKernel.Abstractions.Time;
using Locora.SharedKernel.Exceptions;

namespace Locora.Identity.Domain.Entities;

/// <summary>
/// A Locora account. One role per account, issued as the JWT <c>role</c> claim on sign-in.
/// </summary>
public sealed class User
{
    private User()
    {
    }

    private User(Guid id, string email, string passwordHash, string? displayName, string role, DateTimeOffset now)
    {
        Id = id;
        Email = email;
        PasswordHash = passwordHash;
        DisplayName = displayName;
        Role = role;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public Guid Id { get; private set; }

    /// <summary>Trimmed, lower-cased address; also the sign-in key.</summary>
    public string Email { get; private set; } = string.Empty;

    public string PasswordHash { get; private set; } = string.Empty;

    public string? DisplayName { get; private set; }

    public string Role { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static User Create(
        string email,
        string passwordHash,
        string? displayName,
        string role,
        IDateTimeProvider timeProvider)
        => Create(Guid.NewGuid(), email, passwordHash, displayName, role, timeProvider);

    /// <summary>Provisions an account with a known identity, e.g. the development seed.</summary>
    public static User Create(
        Guid id,
        string email,
        string passwordHash,
        string? displayName,
        string role,
        IDateTimeProvider timeProvider)
    {
        if (id == Guid.Empty)
        {
            throw new DomainException("user.id_required", "A user id is required.");
        }

        string normalized = NormalizeEmail(email);

        if (normalized.Length == 0)
        {
            throw new DomainException("user.email_required", "An email address is required.");
        }

        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new DomainException("user.password_hash_required", "A password hash is required.");
        }

        if (!IsKnownRole(role))
        {
            throw new DomainException("user.invalid_role", "A valid role is required.");
        }

        DateTimeOffset now = timeProvider.UtcNow;

        return new User(
            id,
            normalized,
            passwordHash,
            string.IsNullOrWhiteSpace(displayName) ? null : displayName.Trim(),
            role,
            now);
    }

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    /// <summary>Roles an account can hold. Mirrors the lowercase claims every service authorizes on.</summary>
    public static bool IsKnownRole(string role) => role is "customer" or "merchant" or "courier" or "admin";
}
