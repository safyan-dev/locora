using Locora.Identity.Domain.Entities;

namespace Locora.Identity.Application.Abstractions;

public interface IUserRepository
{
    Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default);

    void Add(User user);
}
