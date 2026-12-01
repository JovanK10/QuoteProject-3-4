using Quotovi.Api.Domain;

namespace Quotovi.Api.Persistence;

// Granica prema bazi.
public interface IUserRepository
{
    Task<AppUser?> GetByIdAsync(Guid id, CancellationToken ct);

    Task<AppUser?> GetByEmailAsync(string normalizedEmail, CancellationToken ct);

    // Vraca false ako je email zauzet. Provera i upis moraju biti atomski.
    Task<bool> TryAddAsync(AppUser user, CancellationToken ct);
}
