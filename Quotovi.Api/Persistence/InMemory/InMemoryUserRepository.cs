using Quotovi.Api.Domain;

namespace Quotovi.Api.Persistence.InMemory;

// Privremena zamena za bazu, da bi API radio odmah. Podaci se gube pri restartu.
public sealed class InMemoryUserRepository : IUserRepository
{
    private readonly Lock _gate = new();
    private readonly Dictionary<Guid, AppUser> _usersById = [];
    private readonly Dictionary<string, AppUser> _usersByEmail = [];

    public Task<AppUser?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(_usersById.GetValueOrDefault(id));
        }
    }

    public Task<AppUser?> GetByEmailAsync(string normalizedEmail, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(_usersByEmail.GetValueOrDefault(normalizedEmail));
        }
    }

    public Task<bool> TryAddAsync(AppUser user, CancellationToken ct)
    {
        lock (_gate)
        {
            if (!_usersByEmail.TryAdd(user.Email, user))
            {
                return Task.FromResult(false);
            }

            _usersById.Add(user.Id, user);
            return Task.FromResult(true);
        }
    }
}
