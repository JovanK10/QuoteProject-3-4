using Quotovi.Api.Domain;

namespace Quotovi.Api.Contracts;

public sealed record QuoteResponse(
    Guid Id,
    string Text,
    string Author,
    string Category,
    string CategoryName,
    Guid CreatedByUserId,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt)
{
    public static QuoteResponse From(Quote quote) => new(
        quote.Id,
        quote.Text,
        quote.Author,
        CategoryCatalog.SlugOf(quote.Category),
        CategoryCatalog.DisplayName(quote.Category),
        quote.CreatedByUserId,
        quote.CreatedAt,
        quote.UpdatedAt);
}
