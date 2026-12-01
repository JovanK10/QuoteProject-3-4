using Quotovi.Api.Domain;

namespace Quotovi.Api.Persistence.InMemory;

// Privremena zamena za bazu, da bi API radio odmah. Podaci se gube pri restartu.
public sealed class InMemoryQuoteRepository : IQuoteRepository
{
    private readonly Lock _gate = new();
    private readonly Dictionary<Guid, Quote> _quotes = [];

    public Task<(IReadOnlyList<Quote> Items, int TotalCount)> ListAsync(
        QuoteCategory? category,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        lock (_gate)
        {
            var matching = _quotes.Values
                .Where(q => category is null || q.Category == category)
                .ToList();

            IReadOnlyList<Quote> items = matching
                .OrderByDescending(q => q.CreatedAt)
                .ThenByDescending(q => q.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            return Task.FromResult((items, matching.Count));
        }
    }

    public Task<Quote?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(_quotes.GetValueOrDefault(id));
        }
    }

    public Task AddAsync(Quote quote, CancellationToken ct)
    {
        lock (_gate)
        {
            _quotes.Add(quote.Id, quote);
        }

        return Task.CompletedTask;
    }

    public Task<bool> UpdateAsync(Quote quote, CancellationToken ct)
    {
        lock (_gate)
        {
            if (!_quotes.ContainsKey(quote.Id))
            {
                return Task.FromResult(false);
            }

            _quotes[quote.Id] = quote;
            return Task.FromResult(true);
        }
    }

    public Task<bool> DeleteAsync(Guid id, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(_quotes.Remove(id));
        }
    }
}
