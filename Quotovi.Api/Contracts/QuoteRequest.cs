using System.ComponentModel.DataAnnotations;
using Quotovi.Api.Domain;

namespace Quotovi.Api.Contracts;

// Isto telo za POST i PUT. Ovde su samo polja koja klijent sme da postavi,
// pa role ili createdByUserId u telu zahteva nemaju nikakav efekat.
public sealed class QuoteRequest
{
    [Required]
    [StringLength(Quote.MaxTextLength)]
    [RegularExpression(Quote.VisibleTextPattern, ErrorMessage = Quote.VisibleTextErrorMessage)]
    public string Text { get; init; } = "";

    [Required]
    [StringLength(Quote.MaxAuthorLength)]
    [RegularExpression(Quote.VisibleTextPattern, ErrorMessage = Quote.VisibleTextErrorMessage)]
    public string Author { get; init; } = "";

    [Required]
    [RegularExpression(CategoryCatalog.SlugPattern, ErrorMessage = CategoryCatalog.SlugErrorMessage)]
    public string Category { get; init; } = "";
}
