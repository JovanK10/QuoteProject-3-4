namespace Quotovi.Api.Domain;

public sealed record CategoryInfo(QuoteCategory Category, string Slug, string Name);

// Jedino mesto gde stoje tekstovi kategorija: API koristi slug, a domen enum.
public static class CategoryCatalog
{
    public const string SlugPattern = "^(ljubav|zivot|sport|vera)$";
    public const string SlugErrorMessage = "Category must be one of: ljubav, zivot, sport, vera.";

    public static IReadOnlyList<CategoryInfo> All { get; } =
    [
        new(QuoteCategory.Ljubav, "ljubav", "Ljubav"),
        new(QuoteCategory.Zivot, "zivot", "Život"),
        new(QuoteCategory.Sport, "sport", "Sport"),
        new(QuoteCategory.Vera, "vera", "Vera")
    ];

    public static QuoteCategory FromSlug(string slug) =>
        All.FirstOrDefault(c => c.Slug == slug)?.Category
        ?? throw new ArgumentException($"Unknown category slug '{slug}'.", nameof(slug));

    public static string SlugOf(QuoteCategory category) => Find(category).Slug;

    public static string DisplayName(QuoteCategory category) => Find(category).Name;

    private static CategoryInfo Find(QuoteCategory category) =>
        All.FirstOrDefault(c => c.Category == category)
        ?? throw new ArgumentOutOfRangeException(nameof(category), category, "Unknown category.");
}
