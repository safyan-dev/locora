namespace Locora.Identity.Application.Abstractions;

/// <summary>Hashes and verifies account passwords (PBKDF2, salted, stored inline).</summary>
public interface IPasswordHasher
{
    string Hash(string password);

    bool Verify(string password, string storedHash);
}
