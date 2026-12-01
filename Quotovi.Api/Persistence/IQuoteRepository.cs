using Quotovi.Api.Domain;

namespace Quotovi.Api.Persistence;

// Granica prema bazi. Implementacija mora da sortira listu po CreatedAt pa po Id (oba opadajuce),
// a TotalCount mora da vazi za isti filter.
public interface IQuoteRepository
{
    Task<(IReadOnlyList<Quote> Items, int TotalCount)> ListAsync(
        QuoteCategory? category,
        int page,
        int pageSize,
        CancellationToken ct);

    Task<Quote?> GetByIdAsync(Guid id, CancellationToken ct);

    Task AddAsync(Quote quote, CancellationToken ct);

    // Vraca false ako quote ne postoji.
    Task<bool> UpdateAsync(Quote quote, CancellationToken ct);

    // Vraca false ako quote ne postoji.
    Task<bool> DeleteAsync(Guid id, CancellationToken ct);
}
